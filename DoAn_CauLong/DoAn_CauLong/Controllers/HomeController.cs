using DoAn_CauLong.Models;
using DoAn_CauLong.ViewModels;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Linq;
using System.Reflection;
using System.Web;
using System.Web.Mvc;
using DoAn_CauLong.Filters; 

namespace DoAn_CauLong.Controllers 
{
    public class HomeController : Controller
    {
        QLDN_CAULONGEntities data = new QLDN_CAULONGEntities();

        public ActionResult Index()
        {
            var sp = data.SanPhams
                         .Where(s => !s.TrangThai)
                         .Include(s => s.LoaiSanPham)
                         .Include(s => s.Hang)
                         .Include(s => s.KhuyenMai)
                         .ToList();
            return View(sp);
        }

        public ActionResult Contact()
        {
            
            return View();
        }

        public ActionResult ChiTietSanPham(int id)
        {
            // 1. Lấy thông tin sản phẩm cơ bản
            var sanPham = data.SanPhams
                .Where(sp => !sp.TrangThai)
                .Include(sp => sp.Hang)
                .Include(sp => sp.LoaiSanPham)
                .Include(sp => sp.KhuyenMai)
                .FirstOrDefault(sp => sp.MaSanPham == id);

            if (sanPham == null)
            {
                return HttpNotFound();
            }

            // Gọi hàm dbo.GiaSauKhuyenMai đã tạo trong SQL Server
            var giaSauGiam = data.Database.SqlQuery<decimal?>(
                "SELECT dbo.GiaSauKhuyenMai(@MaSanPham)",
                new SqlParameter("@MaSanPham", id)
            ).FirstOrDefault();

            // Truyền giá thực tế sang View bằng ViewBag để hiển thị
            // (Nếu Function trả về NULL thì lấy Giá Gốc, nếu Giá Gốc NULL thì bằng 0)
            ViewBag.GiaBanThucTe = giaSauGiam ?? sanPham.GiaGoc ?? 0;
            // ----------------------------------------------------

            // 2. Lấy tất cả biến thể chi tiết (Màu, Size, Thông số vợt)
            var danhSachBienThe = data.ChiTietSanPhams
                .Where(cts => cts.MaSanPham == id)
                .Include(cts => cts.MauSac)
                .Include(cts => cts.Size)
                .Include(cts => cts.ThongSoVots)
                .ToList();

            // 3. Tính trung bình đánh giá 
            var TrungBinhDanhGia = data.Database.SqlQuery<decimal?>(
                "SELECT dbo.TrungBinhDanhGia(@MaSP)",
                new SqlParameter("@MaSP", id)
            ).FirstOrDefault();

            double XepHangTrungBinh = (double)(TrungBinhDanhGia ?? 0.0m);

            // 4. Lấy danh sách phản hồi 
            var danhSachDanhGia = data.PhanHois
                .Where(ph => ph.MaSanPham == id)
                .OrderByDescending(ph => ph.NgayPhanHoi) 
                .ToList();

            int? maLoaiSanPham = sanPham.MaLoai;
            int? maHangSanPham = sanPham.MaHang;
            var sanPhamCungLoai = maLoaiSanPham.HasValue
                ? data.SanPhams
                    .Where(sp => !sp.TrangThai && sp.MaSanPham != id && sp.MaLoai == maLoaiSanPham)
                    .Include(sp => sp.KhuyenMai)
                    .Include(sp => sp.Hang)
                    .OrderByDescending(sp => sp.NgayTao)
                    .Take(4)
                    .ToList()
                : new List<SanPham>();

            // 5. Chuẩn bị ViewModel
            var viewModel = new ProductDetailViewModel
            {
                SanPham = sanPham,
                Variants = danhSachBienThe,
                AverageRating = XepHangTrungBinh,
                ReviewCount = danhSachDanhGia.Count,

                // Lọc Màu và Size duy nhất (Sử dụng GroupBy theo ID để chính xác hơn Distinct object)
                AvailableColors = danhSachBienThe.Where(v => v.MauSac != null)
                                          .Select(v => v.MauSac)
                                          .GroupBy(m => m.MaMau).Select(g => g.FirstOrDefault()).ToList(),

                AvailableSizes = danhSachBienThe.Where(v => v.Size != null)
                                         .Select(v => v.Size)
                                         .GroupBy(s => s.MaSize).Select(g => g.FirstOrDefault()).ToList(),

                // Lấy thông số vợt (giả sử các biến thể có cùng thông số, lấy cái đầu tiên)
                ThongSoVot = danhSachBienThe.SelectMany(v => v.ThongSoVots).FirstOrDefault(),

                Reviews = danhSachDanhGia,
                RelatedByCategory = sanPhamCungLoai
            };

            return View(viewModel);
        }

        // Thêm sản phẩm vào giỏ hàng
        [HttpPost]
        [CheckLogin]
        [ValidateAntiForgeryToken]
        public ActionResult AddToCart(int chiTietId, int quantity)
        {
            try
            {
                // 1. Lấy MaKhachHang hiện tại từ Session
                int maKhachHang = LayMaKhachHangTuSession();
                if (maKhachHang == -1)
                {
                    TempData["Error"] = "Không tìm thấy thông tin khách hàng.";
                    return RedirectToAction("DangNhap", "TaiKhoan");
                }

                // 2. Kiểm tra tồn kho
                var bienThe = data.ChiTietSanPhams.Find(chiTietId);
                if (bienThe == null || data.SanPhams.Any(sp => sp.MaSanPham == bienThe.MaSanPham && sp.TrangThai))
                {
                    TempData["Error"] = "Sản phẩm không tồn tại hoặc đã ngừng kinh doanh.";
                    return Redirect(Request.UrlReferrer?.ToString() ?? Url.Action("Index"));
                }

                // 3. Tìm xem mục hàng đã có trong DB chưa
                var dongGioHangHienCo = data.GioHangs
                    .SingleOrDefault(g => g.MaKhachHang == maKhachHang && g.MaChiTietSanPham == chiTietId);

                int soLuongMoi = 0;
                if (dongGioHangHienCo != null)
                {
                    // Nếu đã có: Cộng dồn số lượng
                    soLuongMoi = (dongGioHangHienCo.SoLuong ?? 0) + quantity;
                }
                else
                {
                    // Nếu chưa có: Gán số lượng mới
                    soLuongMoi = quantity;
                }

                // 4. Kiểm tra tổng số lượng có vượt tồn kho không
                if ((bienThe.SoLuongTon ?? 0) < soLuongMoi)
                {
                    TempData["Error"] = "Số lượng sản phẩm trong giỏ vượt quá tồn kho!";
                    return Redirect(Request.UrlReferrer?.ToString() ?? Url.Action("Index"));
                }

                // 5. Thêm mới hoặc Cập nhật
                if (dongGioHangHienCo == null)
                {
                    var dongGioHangMoi = new GioHang
                    {
                        MaKhachHang = maKhachHang,
                        MaChiTietSanPham = chiTietId,
                        SoLuong = soLuongMoi,
                        NgayThem = DateTime.Now
                    };
                    data.GioHangs.Add(dongGioHangMoi);
                }
                else
                {
                    dongGioHangHienCo.SoLuong = soLuongMoi;
                    dongGioHangHienCo.NgayThem = DateTime.Now;
                    data.Entry(dongGioHangHienCo).State = EntityState.Modified;
                }

                data.SaveChanges();

                // 6. Cập nhật lại Session["GioHangCount"]
                CapNhatSoLuongGioHangTrongSession(maKhachHang);

                TempData["Message"] = "Thêm vào giỏ hàng thành công!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Đã xảy ra lỗi: " + ex.Message;
            }

            // Quay lại trang chi tiết sản phẩm
            return Redirect(Request.UrlReferrer?.ToString() ?? Url.Action("Index"));
        }

        [HttpPost, CheckLogin, ValidateAntiForgeryToken]
        public ActionResult BuyNow(int chiTietId, int quantity)
        {
            var bienThe = data.ChiTietSanPhams.Include(c => c.SanPham).FirstOrDefault(c => c.MaChiTiet == chiTietId);
            if (bienThe == null || bienThe.SanPham == null || bienThe.SanPham.TrangThai || quantity < 1 || quantity > (bienThe.SoLuongTon ?? 0))
            {
                TempData["Error"] = "Sản phẩm không tồn tại hoặc không đủ số lượng.";
                return RedirectToAction("ChiTietSanPham", new { id = bienThe?.MaSanPham ?? 0 });
            }
            Session["BuyNowItem"] = new DoAn_CauLong.ViewModels.CartItemViewModel
            {
                MaChiTietSanPham = chiTietId, SoLuong = quantity, TenSanPham = bienThe.SanPham.TenSanPham,
                GiaBan = bienThe.GiaBan ?? bienThe.SanPham.GiaGoc ?? 0, HinhAnh = bienThe.HinhAnh ?? bienThe.SanPham.HinhAnhDaiDien
            };
            return RedirectToAction("Checkout", "DonHang");
        }

        // Action: Xem Giỏ hàng
        [CheckLogin]
        public ActionResult ViewCart()
        {
            int maKhachHang = LayMaKhachHangTuSession();
            if (maKhachHang == -1)
            {
                TempData["Error"] = "Không tìm thấy thông tin khách hàng.";
                return RedirectToAction("Index");
            }

            // 1. Lấy dữ liệu thô từ Database
            var cacDongGioHang = data.GioHangs
                .Include(g => g.ChiTietSanPham)
                .Include(g => g.ChiTietSanPham.SanPham)
                .Include(g => g.ChiTietSanPham.SanPham.KhuyenMai) // Dòng này cực kỳ quan trọng
                .Include(g => g.ChiTietSanPham.MauSac)
                .Include(g => g.ChiTietSanPham.Size)
                .Where(g => g.MaKhachHang == maKhachHang && !g.ChiTietSanPham.SanPham.TrangThai)
                .OrderByDescending(g => g.NgayThem)
                .ToList();

            var cartViewModels = new List<CartItemViewModel>();

            foreach (var item in cacDongGioHang)
            {
                // --- FIX: Tải thủ công Khuyến Mãi nếu Include thất bại (Phòng hờ) ---
                if (item.ChiTietSanPham.SanPham.KhuyenMai == null && item.ChiTietSanPham.SanPham.MaKhuyenMai != null)
                {
                    // Load trực tiếp từ DB nếu object KhuyenMai chưa có
                    var kmDb = data.KhuyenMais.Find(item.ChiTietSanPham.SanPham.MaKhuyenMai);
                    item.ChiTietSanPham.SanPham.KhuyenMai = kmDb;
                }

                // Tính giá
                decimal giaDaGiam = TinhGiaBanThucTe(item.ChiTietSanPham);

                var viewModel = new CartItemViewModel
                {
                    MaGioHang = item.MaGioHang,
                    MaChiTietSanPham = item.MaChiTietSanPham ?? 0,
                    SoLuong = item.SoLuong ?? 0,
                    SoLuongTon = item.ChiTietSanPham.SoLuongTon ?? 0,
                    TenSanPham = item.ChiTietSanPham.SanPham.TenSanPham,
                    GiaBan = giaDaGiam, // Giá đã tính toán
                    HinhAnh = item.ChiTietSanPham.HinhAnh ?? item.ChiTietSanPham.SanPham.HinhAnhDaiDien,
                    TenMau = item.ChiTietSanPham.MauSac != null ? item.ChiTietSanPham.MauSac.TenMau : "N/A",
                    TenSize = item.ChiTietSanPham.Size != null ? item.ChiTietSanPham.Size.TenSize : "N/A"
                };

                cartViewModels.Add(viewModel);
            }

            return View(cartViewModels);
        }


        [HttpPost]
        [CheckLogin]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateCartQuantity(int maGioHang, int soLuong)
        {
            int maKhachHang = LayMaKhachHangTuSession();
            if (maKhachHang == -1)
            {
                return Json(new { success = false, message = "Vui lòng đăng nhập lại." });
            }

            if (soLuong < 1)
            {
                return Json(new { success = false, message = "Số lượng phải ít nhất là 1." });
            }

            var dongGioHang = data.GioHangs
                .Include(g => g.ChiTietSanPham)
                .FirstOrDefault(g => g.MaGioHang == maGioHang && g.MaKhachHang == maKhachHang);

            if (dongGioHang == null || dongGioHang.ChiTietSanPham == null)
            {
                return Json(new { success = false, message = "Không tìm thấy sản phẩm trong giỏ hàng." });
            }

            int tonKho = dongGioHang.ChiTietSanPham.SoLuongTon ?? 0;
            if (soLuong > tonKho)
            {
                return Json(new
                {
                    success = false,
                    soLuong = dongGioHang.SoLuong ?? 1,
                    message = "Số lượng vượt quá tồn kho (còn " + tonKho + " sản phẩm)."
                });
            }

            dongGioHang.SoLuong = soLuong;
            data.SaveChanges();
            CapNhatSoLuongGioHangTrongSession(maKhachHang);

            decimal giaBan = TinhGiaBanThucTe(dongGioHang.ChiTietSanPham);
            var cacDongGioHang = data.GioHangs
                .Include(g => g.ChiTietSanPham)
                .Where(g => g.MaKhachHang == maKhachHang)
                .ToList();
            decimal tongTien = cacDongGioHang.Sum(g =>
                TinhGiaBanThucTe(g.ChiTietSanPham) * (g.SoLuong ?? 0));

            var culture = System.Globalization.CultureInfo.GetCultureInfo("vi-VN");
            return Json(new
            {
                success = true,
                soLuong = soLuong,
                thanhTien = (giaBan * soLuong).ToString("N0", culture) + " đ",
                tongTien = tongTien.ToString("N0", culture) + " đ",
                gioHangCount = (int)Session["GioHangCount"]
            });
        }

    
        // Hàm này lấy MaKhachHang dựa trên MaTaiKhoan trong Session
        private int LayMaKhachHangTuSession()
        {
            if (Session["MaTaiKhoan"] != null)
            {
                int maTaiKhoan = (int)Session["MaTaiKhoan"];
                var khachHang = data.KhachHangs.FirstOrDefault(kh => kh.MaTaiKhoan == maTaiKhoan);
                if (khachHang != null)
                {
                    return khachHang.MaKhachHang;
                }
            }
            return -1; // Trả về -1 nếu không tìm thấy
        }

        // Hàm này cập nhật số lượng trong Session
        private void CapNhatSoLuongGioHangTrongSession(int maKhachHang)
        {
            int soLuongGioHang = data.GioHangs
                         .Where(g => g.MaKhachHang == maKhachHang && !g.ChiTietSanPham.SanPham.TrangThai)
                         .Sum(g => (int?)g.SoLuong) ?? 0;

            Session["GioHangCount"] = soLuongGioHang;
        }

       
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                data.Dispose();
            }
            base.Dispose(disposing);
        }
        [HttpPost, CheckLogin, ValidateAntiForgeryToken]
        public ActionResult RemoveFromCart(int maGioHang)
        {
            try
            {
                int maKhachHang = LayMaKhachHangTuSession();
                if (maKhachHang == -1)
                {
                    return new HttpStatusCodeResult(System.Net.HttpStatusCode.Unauthorized);
                }

                // Chỉ xóa mục thuộc giỏ của khách đang đăng nhập.
                var dongGioHang = data.GioHangs.SingleOrDefault(g =>
                    g.MaGioHang == maGioHang && g.MaKhachHang == maKhachHang);

                if (dongGioHang != null)
                {
                    data.GioHangs.Remove(dongGioHang);
                    data.SaveChanges();
                    CapNhatSoLuongGioHangTrongSession(maKhachHang);
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi khi xóa sản phẩm: " + ex.Message;
            }

            // 5. Quay lại trang giỏ hàng
            return RedirectToAction("ViewCart");
        }

        // HÀM HỖ TRỢ: TÍNH GIÁ BÁN THỰC TẾ (CÓ TRỪ KHUYẾN MÃI)
        private decimal TinhGiaBanThucTe(ChiTietSanPham item)
        {
            // Kiểm tra null để tránh lỗi runtime
            if (item == null || item.MaSanPham == null)
            {
                return 0;
            }

            try
            {
                // Gọi Function SQL: dbo.GiaSauKhuyenMai(@MaSanPham)
                // Function này đã bao gồm logic: 
                // 1. Kiểm tra ngày bắt đầu/kết thúc
                // 2. Tính % giảm giá
                // 3. Kiểm tra mức giảm tối đa
                var giaSauGiam = data.Database.SqlQuery<decimal?>(
                    "SELECT dbo.GiaSauKhuyenMai(@MaSanPham)",
                    new SqlParameter("@MaSanPham", item.MaSanPham)
                ).FirstOrDefault();

                // Trả về giá đã tính toán (nếu null thì trả về 0)
                return giaSauGiam ?? 0;
            }
            catch (Exception)
            {
                // Trong trường hợp lỗi kết nối DB, trả về giá gốc của sản phẩm cha hoặc giá của biến thể
                return item.SanPham?.GiaGoc ?? item.GiaBan ?? 0;
            }
        }

    }
}
