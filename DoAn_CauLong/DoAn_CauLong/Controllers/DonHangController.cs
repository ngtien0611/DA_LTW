using DoAn_CauLong.Filters;
using DoAn_CauLong.Models;
using DoAn_CauLong.Payment;
using DoAn_CauLong.ViewModels;
using Newtonsoft.Json.Linq;
using QRCoder;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Mvc;

namespace DoAn_CauLong.Controllers
{
    public class DonHangController : Controller
    {
        QLDN_CAULONGEntities data = new QLDN_CAULONGEntities();


        private decimal TinhGiaBanThucTe(ChiTietSanPham item)
        {
            // Kiểm tra null
            if (item == null || item.MaSanPham == null) return 0;

            try
            {
                // Gọi Function SQL: dbo.GiaSauKhuyenMai(@MaSanPham)
                var giaSauGiam = data.Database.SqlQuery<decimal?>(
                    "SELECT dbo.GiaSauKhuyenMai(@MaSanPham)",
                    new System.Data.SqlClient.SqlParameter("@MaSanPham", item.MaSanPham)
                ).FirstOrDefault();

                // Trả về giá từ DB (nếu null thì trả về 0)
                return giaSauGiam ?? 0;
            }
            catch
            {
                // Fallback nếu lỗi kết nối DB
                return item.SanPham?.GiaGoc ?? item.GiaBan ?? 0;
            }
        }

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
                else
                {
                    var taiKhoan = data.TaiKhoans.Find(maTaiKhoan);
                    if (taiKhoan != null)
                    {
                        KhachHang khachHangMoi = new KhachHang();
                        khachHangMoi.MaTaiKhoan = maTaiKhoan;
                        khachHangMoi.HoTen = taiKhoan.TenDangNhap;
                        khachHangMoi.Email = taiKhoan.Email;
                        khachHangMoi.SoDienThoai = "0000000000";
                        khachHangMoi.DiaChi = "Tại cửa hàng";
                        khachHangMoi.NgayTao = DateTime.Now;

                        data.KhachHangs.Add(khachHangMoi);
                        data.SaveChanges();

                        Session["HoTen"] = khachHangMoi.HoTen;
                        return khachHangMoi.MaKhachHang;
                    }
                }
            }
            return -1;
        }


        // HIỂN THỊ TRANG THANH TOÁN

        [CheckLogin]
        public ActionResult Checkout(bool fromCart = false)
        {
            int maKhachHang = LayMaKhachHangTuSession();
            if (maKhachHang == -1)
            {
                return RedirectToAction("DangNhap", "TaiKhoan");
            }

            var khachHang = data.KhachHangs.Find(maKhachHang);

            // Người dùng chủ động thanh toán giỏ hàng thì không dùng dữ liệu Mua ngay
            // còn sót trong session từ lần xem sản phẩm trước.
            if (fromCart) Session.Remove("BuyNowItem");
            var sanPhamMuaNgay = Session["BuyNowItem"] as CartItemViewModel;
            // Lấy giỏ hàng kèm theo thông tin Khuyến Mãi để tính toán
            var cartRawItems = data.GioHangs
                .Where(g => g.MaKhachHang == maKhachHang)
                .Include(g => g.ChiTietSanPham)
                .Include(g => g.ChiTietSanPham.SanPham)
                .Include(g => g.ChiTietSanPham.SanPham.KhuyenMai) // <--- Include bảng Khuyến Mãi
                .Include(g => g.ChiTietSanPham.MauSac)
                .Include(g => g.ChiTietSanPham.Size)
                .ToList();

            if (sanPhamMuaNgay != null)
            {
                cartRawItems = new List<GioHang> { new GioHang { MaKhachHang = maKhachHang, MaChiTietSanPham = sanPhamMuaNgay.MaChiTietSanPham, SoLuong = sanPhamMuaNgay.SoLuong,
                    ChiTietSanPham = data.ChiTietSanPhams.Include(c => c.SanPham).Include(c => c.SanPham.KhuyenMai).Include(c => c.MauSac).Include(c => c.Size).FirstOrDefault(c => c.MaChiTiet == sanPhamMuaNgay.MaChiTietSanPham) } };
                cartRawItems.RemoveAll(g => g.ChiTietSanPham == null);
            }

            if (!cartRawItems.Any())
            {
                TempData["Error"] = "Giỏ hàng của bạn trống. Không thể thanh toán.";
                return RedirectToAction("ViewCart", "Home");
            }

            if (cartRawItems.Any(item => item.ChiTietSanPham?.SanPham?.TrangThai == true))
            {
                TempData["Error"] = "Giỏ hàng có sản phẩm đã ngừng kinh doanh. Vui lòng cập nhật giỏ hàng trước khi thanh toán.";
                return RedirectToAction("ViewCart", "Home");
            }

            // Chuyển đổi sang ViewModel và tính giá đã giảm
            var cartViewModels = new List<CartItemViewModel>();
            foreach (var item in cartRawItems)
            {
                decimal giaThucTe = TinhGiaBanThucTe(item.ChiTietSanPham);

                cartViewModels.Add(new CartItemViewModel
                {
                    MaChiTietSanPham = item.MaChiTietSanPham ?? 0,
                    SoLuong = item.SoLuong ?? 0,
                    TenSanPham = item.ChiTietSanPham.SanPham.TenSanPham,
                    // GÁN GIÁ ĐÃ GIẢM VÀO ĐÂY
                    GiaBan = giaThucTe,
                    HinhAnh = item.ChiTietSanPham.HinhAnh ?? item.ChiTietSanPham.SanPham.HinhAnhDaiDien,
                    TenMau = item.ChiTietSanPham.MauSac != null ? item.ChiTietSanPham.MauSac.TenMau : "N/A",
                    TenSize = item.ChiTietSanPham.Size != null ? item.ChiTietSanPham.Size.TenSize : "N/A"
                });
            }

            var viewModel = new CheckoutViewModel
            {
                CustomerInfo = khachHang,
                CartItems = cartViewModels,
                // Tổng tiền sẽ được tính dựa trên giá đã giảm
                Total = cartViewModels.Sum(item => item.ThanhTien)
            };

            ViewBag.DiaChiGiaoHang = LayDiaChiGiaoHang(maKhachHang);

            ViewBag.MoMoDemoMode = new[]
            {
                ConfigurationManager.AppSettings["Momo:PartnerCode"],
                ConfigurationManager.AppSettings["Momo:AccessKey"],
                ConfigurationManager.AppSettings["Momo:SecretKey"]
            }.Any(string.IsNullOrWhiteSpace);

            return View(viewModel);
        }

        private List<DiaChiGiaoHangViewModel> LayDiaChiGiaoHang(int maKhachHang)
        {
            return data.Database.SqlQuery<DiaChiGiaoHangViewModel>(
                "SELECT MaDiaChi, HoTen, SoDienThoai, DiaChi, MacDinh FROM DiaChiGiaoHang WHERE MaKhachHang = @MaKhachHang ORDER BY MacDinh DESC, MaDiaChi DESC",
                new System.Data.SqlClient.SqlParameter("@MaKhachHang", maKhachHang)).ToList();
        }

        [CheckLogin]
        public ActionResult DiaChi(bool returnToCheckout = false)
        {
            int maKhachHang = LayMaKhachHangTuSession();
            if (maKhachHang == -1) return RedirectToAction("DangNhap", "TaiKhoan");
            ViewBag.ReturnToCheckout = returnToCheckout;
            return View(LayDiaChiGiaoHang(maKhachHang));
        }

        [HttpPost, CheckLogin, ValidateAntiForgeryToken]
        public ActionResult LuuDiaChi(string HoTen, string SoDienThoai, string DiaChi, bool returnToCheckout = false)
        {
            int maKhachHang = LayMaKhachHangTuSession();
            if (maKhachHang == -1) return new HttpStatusCodeResult(HttpStatusCode.Unauthorized);
            if (string.IsNullOrWhiteSpace(HoTen) || string.IsNullOrWhiteSpace(SoDienThoai) || string.IsNullOrWhiteSpace(DiaChi))
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            data.Database.ExecuteSqlCommand(
                "INSERT INTO DiaChiGiaoHang (MaKhachHang, HoTen, SoDienThoai, DiaChi, MacDinh) VALUES (@MaKH, @HoTen, @SDT, @DiaChi, CASE WHEN NOT EXISTS (SELECT 1 FROM DiaChiGiaoHang WHERE MaKhachHang=@MaKH) THEN 1 ELSE 0 END)",
                new System.Data.SqlClient.SqlParameter("@MaKH", maKhachHang), new System.Data.SqlClient.SqlParameter("@HoTen", HoTen.Trim()),
                new System.Data.SqlClient.SqlParameter("@SDT", SoDienThoai.Trim()), new System.Data.SqlClient.SqlParameter("@DiaChi", DiaChi.Trim()));
            return returnToCheckout ? (ActionResult)RedirectToAction("Checkout") : RedirectToAction("DiaChi");
        }

        [HttpPost, CheckLogin, ValidateAntiForgeryToken]
        public ActionResult CapNhatDiaChi(int id, string HoTen, string SoDienThoai, string DiaChi, bool returnToCheckout = false)
        {
            int maKhachHang = LayMaKhachHangTuSession();
            if (maKhachHang == -1) return new HttpStatusCodeResult(HttpStatusCode.Unauthorized);
            HoTen = (HoTen ?? string.Empty).Trim();
            SoDienThoai = (SoDienThoai ?? string.Empty).Trim();
            DiaChi = (DiaChi ?? string.Empty).Trim();
            if (HoTen.Length == 0 || HoTen.Length > 100
                || DiaChi.Length == 0 || DiaChi.Length > 500
                || SoDienThoai.Length > 20
                || !Regex.IsMatch(SoDienThoai, @"^\+?[0-9][0-9\s-]{7,17}$")
                || Regex.Replace(SoDienThoai, @"\D", string.Empty).Length < 9
                || Regex.Replace(SoDienThoai, @"\D", string.Empty).Length > 15)
            {
                TempData["Error"] = "Thông tin địa chỉ không hợp lệ. Hãy kiểm tra họ tên, số điện thoại và địa chỉ.";
                return RedirectToAction("DiaChi", new { returnToCheckout });
            }

            data.Database.ExecuteSqlCommand("UPDATE DiaChiGiaoHang SET HoTen=@HoTen, SoDienThoai=@SDT, DiaChi=@DiaChi WHERE MaDiaChi=@Id AND MaKhachHang=@MaKH",
                new System.Data.SqlClient.SqlParameter("@HoTen", HoTen), new System.Data.SqlClient.SqlParameter("@SDT", SoDienThoai),
                new System.Data.SqlClient.SqlParameter("@DiaChi", DiaChi), new System.Data.SqlClient.SqlParameter("@Id", id), new System.Data.SqlClient.SqlParameter("@MaKH", maKhachHang));
            return RedirectToAction("DiaChi", new { returnToCheckout });
        }

        [HttpPost, CheckLogin, ValidateAntiForgeryToken]
        public ActionResult XoaDiaChi(int id, bool returnToCheckout = false)
        {
            int maKhachHang = LayMaKhachHangTuSession();
            if (maKhachHang == -1) return new HttpStatusCodeResult(HttpStatusCode.Unauthorized);
            data.Database.ExecuteSqlCommand("DELETE FROM DiaChiGiaoHang WHERE MaDiaChi=@Id AND MaKhachHang=@MaKH",
                new System.Data.SqlClient.SqlParameter("@Id", id), new System.Data.SqlClient.SqlParameter("@MaKH", maKhachHang));
            return RedirectToAction("DiaChi", new { returnToCheckout });
        }


        // XỬ LÝ ĐẶT HÀNG VÀ LƯU DATABASE

        [HttpPost]
        [CheckLogin]
        [ValidateAntiForgeryToken]
        public ActionResult Checkout(string HoTenNhan, string SoDienThoaiNhan, string DiaChiGiao, string GhiChu, int? MaDiaChi, string PhuongThucThanhToan)
        {
            int maKhachHang = LayMaKhachHangTuSession();
            if (maKhachHang == -1) return RedirectToAction("DangNhap", "TaiKhoan");

            // Lấy giỏ hàng (Code cũ của bạn)
            var sanPhamMuaNgay = Session["BuyNowItem"] as CartItemViewModel;
            var cacDongGioHang = data.GioHangs.Where(g => g.MaKhachHang == maKhachHang)
                                .Include(g => g.ChiTietSanPham).Include(g => g.ChiTietSanPham.SanPham)
                                .Include(g => g.ChiTietSanPham.SanPham.KhuyenMai).ToList();
            if (sanPhamMuaNgay != null)
            {
                var bienThe = data.ChiTietSanPhams.Include(c => c.SanPham).Include(c => c.SanPham.KhuyenMai).FirstOrDefault(c => c.MaChiTiet == sanPhamMuaNgay.MaChiTietSanPham);
                cacDongGioHang = bienThe == null ? new List<GioHang>() : new List<GioHang> { new GioHang { MaKhachHang = maKhachHang, MaChiTietSanPham = sanPhamMuaNgay.MaChiTietSanPham, SoLuong = sanPhamMuaNgay.SoLuong, ChiTietSanPham = bienThe } };
            }

            if (!cacDongGioHang.Any())
            {
                TempData["Error"] = "Giỏ hàng của bạn trống.";
                return RedirectToAction("ViewCart", "Home");
            }

            if (cacDongGioHang.Any(item => item.ChiTietSanPham?.SanPham?.TrangThai == true))
            {
                TempData["Error"] = "Đơn hàng có sản phẩm đã ngừng kinh doanh, không thể đặt hàng.";
                return RedirectToAction("ViewCart", "Home");
            }

            if (MaDiaChi.HasValue)
            {
                var address = data.Database.SqlQuery<DiaChiGiaoHangViewModel>("SELECT MaDiaChi, HoTen, SoDienThoai, DiaChi, MacDinh FROM DiaChiGiaoHang WHERE MaDiaChi=@Id AND MaKhachHang=@MaKH",
                    new System.Data.SqlClient.SqlParameter("@Id", MaDiaChi.Value), new System.Data.SqlClient.SqlParameter("@MaKH", maKhachHang)).FirstOrDefault();
                if (address == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest, "Địa chỉ không hợp lệ.");
                HoTenNhan = address.HoTen; SoDienThoaiNhan = address.SoDienThoai; DiaChiGiao = address.DiaChi;
            }
            GhiChu = LamSachGhiChu(GhiChu);
            bool thanhToanQR = PhuongThucThanhToan == "QR";
            if (thanhToanQR) GhiChu = ((GhiChu ?? "").Trim() + " [Chuyển khoản QR Agribank - chờ nhân viên xác nhận]").Trim();

            // --- CẤU HÌNH RETRY ---
            int retryCount = 0;
            bool success = false;
            const int MaxRetries = 3; // Thử tối đa 3 lần

            while (retryCount < MaxRetries && !success)
            {
                using (var transaction = data.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
                {
                    try
                    {
                        // 1. KIỂM TRA & TRỪ TỒN KHO
                        foreach (var item in cacDongGioHang)
                        {
                            // Serializable: Lệnh Find này sẽ tạo Shared Lock (Khóa S) ngay lập tức
                            var spTrongKho = data.ChiTietSanPhams.Find(item.MaChiTietSanPham);

                            if (spTrongKho == null) throw new Exception("Sản phẩm không tồn tại.");
                            if (spTrongKho.SoLuongTon < item.SoLuong) throw new Exception($"Sản phẩm {spTrongKho.SanPham.TenSanPham} vừa hết hàng.");

                            spTrongKho.SoLuongTon -= item.SoLuong;
                            data.Entry(spTrongKho).State = EntityState.Modified;
                        }

                        // 2. TẠO ĐƠN HÀNG (Giữ nguyên logic của bạn)
                        var maDHParam = new System.Data.SqlClient.SqlParameter("@MaDonHang_OUT", System.Data.SqlDbType.Int) { Direction = System.Data.ParameterDirection.Output };
                        data.Database.ExecuteSqlCommand("EXEC ThemDonHang @MaKhachHang, @DiaChi, @SoDienThoai, @GhiChu, @MaDonHang_OUT OUTPUT",
                            new System.Data.SqlClient.SqlParameter("@MaKhachHang", maKhachHang),
                            new System.Data.SqlClient.SqlParameter("@DiaChi", DiaChiGiao),
                            new System.Data.SqlClient.SqlParameter("@SoDienThoai", SoDienThoaiNhan),
                            new System.Data.SqlClient.SqlParameter("@GhiChu", GhiChu), maDHParam);

                        int maDonHangMoi = (int)maDHParam.Value;
                        decimal tongTienDonHang = 0;

                        // 3. LƯU CHI TIẾT
                        foreach (var item in cacDongGioHang)
                        {
                            decimal giaDaGiam = TinhGiaBanThucTe(item.ChiTietSanPham);
                            var chiTietDH = new ChiTietDonHang { MaDonHang = maDonHangMoi, MaChiTietSanPham = item.MaChiTietSanPham, SoLuong = item.SoLuong, DonGia = giaDaGiam, ThanhTien = (item.SoLuong ?? 0) * giaDaGiam };
                            data.ChiTietDonHangs.Add(chiTietDH);
                            tongTienDonHang += chiTietDH.ThanhTien ?? 0;
                        }

                        // 4. UPDATE TỔNG TIỀN & XÓA GIỎ
                        var donHangMoi = data.DonHangs.Find(maDonHangMoi);
                        if (donHangMoi != null) { donHangMoi.TongTien = tongTienDonHang; donHangMoi.TongTienSauGiam = tongTienDonHang; data.Entry(donHangMoi).State = EntityState.Modified; }
                        if (sanPhamMuaNgay == null) data.GioHangs.RemoveRange(cacDongGioHang);

                        // 5. SAVE & COMMIT
                        data.SaveChanges();
                        transaction.Commit();

                        success = true; // Đánh dấu thành công để thoát vòng lặp
                        if (sanPhamMuaNgay != null) Session.Remove("BuyNowItem");
                        else Session["GioHangCount"] = 0;
                        TempData["Success"] = "Đặt hàng thành công! Đơn hàng #" + maDonHangMoi;
                        if (thanhToanQR) Session["QrOrderId"] = maDonHangMoi;
                    }
                    catch (System.Data.Entity.Infrastructure.DbUpdateException ex)
                    {
                        // BẮT LỖI DEADLOCK (Mã lỗi 1205)
                        var sqlEx = ex.InnerException?.InnerException as System.Data.SqlClient.SqlException;
                        if (sqlEx != null && sqlEx.Number == 1205)
                        {
                            retryCount++;
                            transaction.Rollback(); // Hủy để thử lại
                            if (retryCount < MaxRetries)
                            {
                                System.Threading.Thread.Sleep(1000); // Chờ 1 giây
                                continue; // Quay lại đầu vòng while
                            }
                        }
                        // Nếu lỗi khác hoặc hết lượt retry
                        transaction.Rollback();
                        TempData["Error"] = "Lỗi hệ thống (Deadlock) hoặc lỗi dữ liệu.";
                        return RedirectToAction("ViewCart", "Home");
                    }
                    catch (Exception ex)
                    {
                        TempData["Error"] = "Lỗi: " + ex.Message;
                        return RedirectToAction("ViewCart", "Home");
                    }
                }
            }

            if (success && thanhToanQR) return RedirectToAction("QrPayment");
            return RedirectToAction("Index");
        }

        [CheckLogin]
        public ActionResult QrPayment()
        {
            int maKhachHang = LayMaKhachHangTuSession();
            if (maKhachHang == -1) return RedirectToAction("DangNhap", "TaiKhoan");
            if (!(Session["QrOrderId"] is int)) return RedirectToAction("Index");
            int orderId = (int)Session["QrOrderId"];
            var donHang = data.DonHangs.FirstOrDefault(d => d.MaDonHang == orderId && d.MaKhachHang == maKhachHang);
            if (donHang == null) return RedirectToAction("Index");
            // VietQR Quick Link nhận mã BIN chính thức của Agribank (970405).
            ViewBag.QrUrl = "https://img.vietqr.io/image/970405-0967118278-qr_only.png?amount="
                + ((long)Math.Round(donHang.TongTienSauGiam ?? donHang.TongTien ?? 0, MidpointRounding.AwayFromZero))
                + "&addInfo=" + HttpUtility.UrlEncode("DH" + donHang.MaDonHang)
                + "&accountName=" + HttpUtility.UrlEncode("NGUYEN DUC TRI");
            return View(donHang);
        }


        [CheckLogin]
        public ActionResult Index()
        {
            int maKhachHang = LayMaKhachHangTuSession();
            if (maKhachHang == -1)
            {
                return RedirectToAction("DangNhap", "TaiKhoan");
            }

            var danhSachDonHang = data.DonHangs
                             .Include(d => d.KhachHang)
                             .Where(d => d.MaKhachHang == maKhachHang)
                             .OrderByDescending(d => d.NgayDat)
                             .ToList();

            ViewBag.DaDanhGiaDonHangs = data.Database.SqlQuery<int>(
                "SELECT DISTINCT MaDonHang FROM PhanHoi WHERE MaKhachHang = @MaKH AND MaDonHang IS NOT NULL",
                new System.Data.SqlClient.SqlParameter("@MaKH", maKhachHang)).ToList();
            return View(danhSachDonHang);
        }

        [CheckLogin]
        public ActionResult Details(int id)
        {
            int maKhachHang = LayMaKhachHangTuSession();
            if (maKhachHang == -1)
            {
                return RedirectToAction("DangNhap", "TaiKhoan");
            }

            var donHang = data.DonHangs
                .Include(d => d.KhachHang)
                .Include(d => d.ChiTietDonHangs.Select(ct => ct.ChiTietSanPham.SanPham))
                .Include(d => d.ChiTietDonHangs.Select(ct => ct.ChiTietSanPham.MauSac))
                .Include(d => d.ChiTietDonHangs.Select(ct => ct.ChiTietSanPham.Size))
                .FirstOrDefault(d => d.MaDonHang == id && d.MaKhachHang == maKhachHang);

            if (donHang == null)
            {
                TempData["Error"] = "Không tìm thấy đơn hàng.";
                return RedirectToAction("Index");
            }

            ViewBag.DaDanhGiaDonHang = data.Database.SqlQuery<int>(
                "SELECT COUNT(1) FROM PhanHoi WHERE MaDonHang = @MaDonHang AND MaKhachHang = @MaKH",
                new System.Data.SqlClient.SqlParameter("@MaDonHang", id),
                new System.Data.SqlClient.SqlParameter("@MaKH", maKhachHang)).Single() > 0;
            return View(donHang);
        }

        [HttpPost]
        [CheckLogin]
        [ValidateAntiForgeryToken]
        public ActionResult HuyDonHang(int id)
        {
            int maKhachHang = LayMaKhachHangTuSession();
            if (maKhachHang == -1) return RedirectToAction("DangNhap", "TaiKhoan");

            using (var transaction = data.Database.BeginTransaction())
            {
                try
                {
                    var donHang = data.DonHangs.FirstOrDefault(d => d.MaDonHang == id && d.MaKhachHang == maKhachHang);
                    if (donHang == null)
                    {
                        TempData["Error"] = "Không tìm thấy đơn hàng.";
                        return RedirectToAction("Index");
                    }

                    if (donHang.TrangThai != "Chờ xác nhận")
                    {
                        TempData["Error"] = "Đơn hàng đang xử lý, không thể hủy.";
                        return RedirectToAction("Index");
                    }

                    donHang.TrangThai = "Yêu cầu hủy";
                    donHang.GhiChu = (donHang.GhiChu ?? "") + "\n[Lý do yêu cầu hủy] Khách hàng gửi yêu cầu hủy đơn.";
                    data.Entry(donHang).State = EntityState.Modified;
                    data.SaveChanges();
                    transaction.Commit();

                    TempData["Success"] = "Đã gửi yêu cầu hủy đơn #" + id + ". Vui lòng chờ nhân viên xác nhận.";
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["Error"] = "Lỗi: " + ex.Message;
                }
            }
            return RedirectToAction("Index");
        }

        [HttpPost, CheckLogin, ValidateAntiForgeryToken]
        public ActionResult YeuCauHuyDon(int id, string lyDo)
        {
            int maKhachHang = LayMaKhachHangTuSession();
            if (maKhachHang == -1) return RedirectToAction("DangNhap", "TaiKhoan");
            if (string.IsNullOrWhiteSpace(lyDo)) { TempData["Error"] = "Vui lòng chọn lý do hủy đơn."; return RedirectToAction("Details", new { id }); }
            var donHang = data.DonHangs.FirstOrDefault(d => d.MaDonHang == id && d.MaKhachHang == maKhachHang);
            if (donHang == null) return HttpNotFound();
            if (donHang.TrangThai != "Chờ xác nhận") { TempData["Error"] = "Chỉ có thể yêu cầu hủy đơn đang chờ xác nhận."; return RedirectToAction("Details", new { id }); }
            donHang.GhiChu = (donHang.GhiChu ?? "") + "\n[Lý do yêu cầu hủy] " + LamSachGhiChu(lyDo.Trim());
            donHang.TrangThai = "Yêu cầu hủy";
            data.SaveChanges();
            TempData["Success"] = "Đã gửi yêu cầu hủy. Vui lòng chờ nhân viên xác nhận.";
            return RedirectToAction("Details", new { id });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) data.Dispose();
            base.Dispose(disposing);
        }

        [HttpPost]
        [CheckLogin]
        [ValidateAntiForgeryToken]
        public ActionResult PaymentMoMo(string HoTenNhan, string SoDienThoaiNhan, string DiaChiGiao, string GhiChu, int? MaDiaChi)
        {
            // 1. Kiểm tra đăng nhập
            int maKhachHang = LayMaKhachHangTuSession();
            if (maKhachHang == -1) return RedirectToAction("DangNhap", "TaiKhoan");

            if (MaDiaChi.HasValue)
            {
                var address = data.Database.SqlQuery<DiaChiGiaoHangViewModel>("SELECT MaDiaChi, HoTen, SoDienThoai, DiaChi, MacDinh FROM DiaChiGiaoHang WHERE MaDiaChi=@Id AND MaKhachHang=@MaKH",
                    new System.Data.SqlClient.SqlParameter("@Id", MaDiaChi.Value), new System.Data.SqlClient.SqlParameter("@MaKH", maKhachHang)).FirstOrDefault();
                if (address == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest, "Địa chỉ không hợp lệ.");
                HoTenNhan = address.HoTen; SoDienThoaiNhan = address.SoDienThoai; DiaChiGiao = address.DiaChi;
            }

            string endpoint = ConfigurationManager.AppSettings["Momo:EndPoint"];
            string partnerCode = ConfigurationManager.AppSettings["Momo:PartnerCode"];
            string accessKey = ConfigurationManager.AppSettings["Momo:AccessKey"];
            string secretKey = ConfigurationManager.AppSettings["Momo:SecretKey"];
            string redirectUrl = ConfigurationManager.AppSettings["Momo:ReturnUrl"];
            string ipnUrl = ConfigurationManager.AppSettings["Momo:NotifyUrl"];
            bool useDemoMode = new[] { partnerCode, accessKey, secretKey }
                .Any(string.IsNullOrWhiteSpace);
            if (!useDemoMode && new[] { endpoint, redirectUrl, ipnUrl }.Any(string.IsNullOrWhiteSpace))
            {
                TempData["Error"] = "Thiếu endpoint hoặc URL callback MoMo trong Web.config.";
                return RedirectToAction("Checkout");
            }

            // Mua ngay thanh toán trực tiếp từ Session, không lấy sản phẩm trong giỏ hàng.
            var sanPhamMuaNgay = Session["BuyNowItem"] as CartItemViewModel;
            var cacDongGioHang = data.GioHangs
                .Where(g => g.MaKhachHang == maKhachHang)
                .Include(g => g.ChiTietSanPham)
                .Include(g => g.ChiTietSanPham.SanPham)
                .Include(g => g.ChiTietSanPham.SanPham.KhuyenMai) // QUAN TRỌNG: Include Khuyến mãi
                .ToList();

            if (sanPhamMuaNgay != null)
            {
                var bienThe = data.ChiTietSanPhams
                    .Include(c => c.SanPham)
                    .Include(c => c.SanPham.KhuyenMai)
                    .FirstOrDefault(c => c.MaChiTiet == sanPhamMuaNgay.MaChiTietSanPham);
                cacDongGioHang = bienThe == null
                    ? new List<GioHang>()
                    : new List<GioHang> { new GioHang
                    {
                        MaKhachHang = maKhachHang,
                        MaChiTietSanPham = sanPhamMuaNgay.MaChiTietSanPham,
                        SoLuong = sanPhamMuaNgay.SoLuong,
                        ChiTietSanPham = bienThe
                    } };
            }

            if (!cacDongGioHang.Any())
            {
                TempData["Error"] = "Không có sản phẩm hợp lệ để thanh toán. Vui lòng kiểm tra lại giỏ hàng.";
                return RedirectToAction("Checkout");
            }

            if (cacDongGioHang.Any(item => item.ChiTietSanPham?.SanPham?.TrangThai == true))
            {
                TempData["Error"] = "Đơn hàng có sản phẩm đã ngừng kinh doanh, không thể thanh toán.";
                return RedirectToAction("ViewCart", "Home");
            }

            // 3. Tính tổng tiền dựa trên GIÁ THỰC TẾ (đã trừ khuyến mãi)
            decimal tongTienDonHang = 0;
            foreach (var item in cacDongGioHang)
            {
                decimal giaDaGiam = TinhGiaBanThucTe(item.ChiTietSanPham);
                tongTienDonHang += giaDaGiam * (item.SoLuong ?? 0);
            }

            // MoMo yêu cầu số tiền là string số nguyên (VND)
            string amount = ((long)Math.Round(tongTienDonHang, MidpointRounding.AwayFromZero))
                .ToString(System.Globalization.CultureInfo.InvariantCulture);

            // 4. TẠO ĐƠN HÀNG "TẠM" VÀO DB (Trạng thái chờ thanh toán)
            // Ta cần ID đơn hàng để gửi sang MoMo
            int maDonHangMoi = 0;
            using (var transaction = data.Database.BeginTransaction())
            {
                try
                {
                    var maDHParam = new System.Data.SqlClient.SqlParameter("@MaDonHang_OUT", System.Data.SqlDbType.Int)
                    {
                        Direction = System.Data.ParameterDirection.Output
                    };

                    // Gọi store procedure tạo đơn hàng giống hệt hàm Checkout
                    data.Database.ExecuteSqlCommand(
                        "EXEC ThemDonHang @MaKhachHang, @DiaChi, @SoDienThoai, @GhiChu, @MaDonHang_OUT OUTPUT",
                        new System.Data.SqlClient.SqlParameter("@MaKhachHang", maKhachHang),
                        new System.Data.SqlClient.SqlParameter("@DiaChi", DiaChiGiao ?? "Tại cửa hàng"), // Fallback nếu null
                        new System.Data.SqlClient.SqlParameter("@SoDienThoai", SoDienThoaiNhan ?? "0000000000"),
                        new System.Data.SqlClient.SqlParameter("@GhiChu", LamSachGhiChu(GhiChu ?? string.Empty)
                            + (useDemoMode ? " (Thanh toán MoMo mô phỏng)" : " (Thanh toán qua MoMo)")
                            + (sanPhamMuaNgay != null ? " (Mua ngay)" : string.Empty)),
                        maDHParam
                    );

                    maDonHangMoi = (int)maDHParam.Value;

                    // Lưu chi tiết đơn hàng
                    foreach (var item in cacDongGioHang)
                    {
                        decimal giaDaGiam = TinhGiaBanThucTe(item.ChiTietSanPham);
                        var chiTietDH = new ChiTietDonHang
                        {
                            MaDonHang = maDonHangMoi,
                            MaChiTietSanPham = item.MaChiTietSanPham,
                            SoLuong = item.SoLuong,
                            DonGia = giaDaGiam,
                            ThanhTien = (item.SoLuong ?? 0) * giaDaGiam
                        };
                        data.ChiTietDonHangs.Add(chiTietDH);
                    }

                    // Cập nhật tổng tiền
                    var donHangMoi = data.DonHangs.Find(maDonHangMoi);
                    donHangMoi.TongTien = tongTienDonHang;
                    donHangMoi.TongTienSauGiam = tongTienDonHang;
                    // Đánh dấu trạng thái là Đang chờ thanh toán MoMo (hoặc bạn có thể thêm cột StatusPayment riêng)
                    donHangMoi.TrangThai = "Chờ thanh toán MoMo";

                    data.SaveChanges();
                    transaction.Commit();
                }
                catch (Exception)
                {
                    transaction.Rollback();
                    TempData["Error"] = "Không thể tạo đơn hàng thanh toán MoMo. Vui lòng thử lại.";
                    return RedirectToAction("Checkout"); // Quay lại nếu lỗi tạo đơn
                }
            }

            if (useDemoMode)
            {
                return RedirectToAction("MoMoDemo", new { id = maDonHangMoi });
            }

            // 5. Cấu hình MoMo
            string orderInfo = "Thanh toan don hang #" + maDonHangMoi;
            string requestType = "captureWallet";

            // QUAN TRỌNG: Dùng Mã Đơn Hàng vừa tạo làm OrderId của MoMo
            string orderId = maDonHangMoi.ToString() + "_" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            string requestId = Guid.NewGuid().ToString();
            string extraData = "";

            // 6. Tạo chữ ký
            string rawHash = "accessKey=" + accessKey +
                "&amount=" + amount +
                "&extraData=" + extraData +
                "&ipnUrl=" + ipnUrl +
                "&orderId=" + orderId +
                "&orderInfo=" + orderInfo +
                "&partnerCode=" + partnerCode +
                "&redirectUrl=" + redirectUrl +
                "&requestId=" + requestId +
                "&requestType=" + requestType;

            MomoSecurity crypto = new MomoSecurity();
            string signature = crypto.signSHA256(rawHash, secretKey);

            JObject message = new JObject
            {
                { "partnerCode", partnerCode },
                { "partnerName", "Test" },
                { "storeId", "MomoTestStore" },
                { "requestId", requestId },
                { "amount", amount },
                { "orderId", orderId },
                { "orderInfo", orderInfo },
                { "redirectUrl", redirectUrl },
                { "ipnUrl", ipnUrl },
                { "lang", "vi" },
                { "extraData", extraData },
                { "requestType", requestType },
                { "signature", signature }
            };

            string responseFromMomo = SendPaymentRequest(endpoint, message.ToString());

            // ✅ FIX: Kiểm tra response trước khi redirect
            JObject jmessage;
            try
            {
                jmessage = JObject.Parse(responseFromMomo);
            }
            catch
            {
                var donHangTam = data.DonHangs.Find(maDonHangMoi);
                if (donHangTam != null)
                {
                    donHangTam.TrangThai = "Đã hủy";
                    data.SaveChanges();
                }
                TempData["Error"] = responseFromMomo;
                return RedirectToAction("Checkout");
            }

            // Lấy mã lỗi và payUrl từ MoMo
            string momoResultCode = jmessage["resultCode"]?.ToString();
            string payUrl = jmessage["payUrl"]?.ToString();

            // resultCode = 0 là thành công, có payUrl
            if (momoResultCode != "0" || string.IsNullOrEmpty(payUrl))
            {
                string momoMessage = jmessage["message"]?.ToString() ?? "Không rõ lỗi";
                TempData["Error"] = $"MoMo từ chối giao dịch (Code {momoResultCode}): {momoMessage}";
                // Hủy đơn hàng tạm vừa tạo
                var donHangTam = data.DonHangs.Find(maDonHangMoi);
                if (donHangTam != null)
                {
                    donHangTam.TrangThai = "Đã hủy";
                    data.SaveChanges();
                }
                return RedirectToAction("Checkout");
            }

            return Redirect(payUrl);
        }

        [CheckLogin]
        public ActionResult MoMoDemo(int id)
        {
            Response.ContentType = "text/html; charset=utf-8";
            Response.ContentEncoding = System.Text.Encoding.UTF8;
            Response.Charset = "utf-8";

            int maKhachHang = LayMaKhachHangTuSession();
            var donHang = data.DonHangs.FirstOrDefault(d => d.MaDonHang == id
                && d.MaKhachHang == maKhachHang
                && d.TrangThai == "Chờ thanh toán MoMo"
                && d.GhiChu.Contains("(Thanh toán MoMo mô phỏng)"));

            if (donHang == null)
            {
                TempData["Error"] = "Không tìm thấy đơn hàng mô phỏng đang chờ thanh toán.";
                return RedirectToAction("Index");
            }

            string qrPayload = "MOMO DEMO PAYMENT|PARTNER=BUSINESS DEMO|ORDER=" + donHang.MaDonHang
                + "|AMOUNT=" + Math.Round(donHang.TongTienSauGiam ?? donHang.TongTien ?? 0,
                    MidpointRounding.AwayFromZero).ToString(System.Globalization.CultureInfo.InvariantCulture)
                + "|NO REAL PAYMENT";
            var qrGenerator = new QRCodeGenerator();
            var qrData = qrGenerator.CreateQrCode(qrPayload, QRCodeGenerator.ECCLevel.H);
            var qrCode = new PngByteQRCode(qrData);
            ViewBag.QrImageBase64 = Convert.ToBase64String(qrCode.GetGraphic(8));

            return View(donHang);
        }

        [HttpPost]
        [CheckLogin]
        [ValidateAntiForgeryToken]
        public ActionResult ConfirmMoMoDemo(int id)
        {
            int maKhachHang = LayMaKhachHangTuSession();
            var donHang = data.DonHangs
                .Include(d => d.ChiTietDonHangs.Select(ct => ct.ChiTietSanPham))
                .FirstOrDefault(d => d.MaDonHang == id
                    && d.MaKhachHang == maKhachHang
                    && d.TrangThai == "Chờ thanh toán MoMo"
                    && d.GhiChu.Contains("(Thanh toán MoMo mô phỏng)"));

            if (donHang == null)
            {
                TempData["Error"] = "Đơn hàng mô phỏng không hợp lệ hoặc đã được xử lý.";
                return RedirectToAction("Index");
            }

            using (var transaction = data.Database.BeginTransaction())
            {
                try
                {
                    if (!ChuyenTrangThaiMoMo(id, true))
                        return RedirectToAction("Index");

                    foreach (var item in donHang.ChiTietDonHangs)
                    {
                        var soLuong = item.SoLuong ?? 0;
                        if (soLuong <= 0 || data.Database.ExecuteSqlCommand(
                            "UPDATE dbo.ChiTietSanPham SET SoLuongTon=SoLuongTon-@p0 WHERE MaChiTiet=@p1 AND SoLuongTon>=@p0",
                            soLuong, item.MaChiTietSanPham) != 1)
                            throw new InvalidOperationException("Sản phẩm không đủ tồn kho để xác nhận đơn hàng.");
                    }

                    if (donHang.GhiChu == null || !donHang.GhiChu.Contains("(Mua ngay)"))
                    {
                        var cacDongGioHang = data.GioHangs.Where(g => g.MaKhachHang == maKhachHang).ToList();
                        data.GioHangs.RemoveRange(cacDongGioHang);
                    }
                    data.SaveChanges();
                    transaction.Commit();

                    if (donHang.GhiChu == null || !donHang.GhiChu.Contains("(Mua ngay)"))
                        Session["GioHangCount"] = 0;
                    else
                        Session.Remove("BuyNowItem");
                    TempData["Success"] = "Thanh toán MoMo mô phỏng thành công. Đơn hàng đang chờ cửa hàng xác nhận. Không có tiền thật được trừ.";
                    return RedirectToAction("Details", new { id = id });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["Error"] = ex.Message;
                    return RedirectToAction("MoMoDemo", new { id = id });
                }
            }
        }

        [HttpPost]
        [CheckLogin]
        [ValidateAntiForgeryToken]
        public ActionResult CancelMoMoDemo(int id)
        {
            int maKhachHang = LayMaKhachHangTuSession();
            var donHang = data.DonHangs.FirstOrDefault(d => d.MaDonHang == id
                && d.MaKhachHang == maKhachHang
                && d.TrangThai == "Chờ thanh toán MoMo"
                && d.GhiChu.Contains("(Thanh toán MoMo mô phỏng)"));

            if (donHang != null)
            {
                ChuyenTrangThaiMoMo(id, false);
            }

            return donHang != null && donHang.GhiChu != null && donHang.GhiChu.Contains("(Mua ngay)")
                ? (ActionResult)RedirectToAction("Checkout")
                : RedirectToAction("ViewCart", "Home");
        }

        // Hàm gửi request POST (Helper private)
        private string SendPaymentRequest(string endpoint, string postJsonString)
        {
            try
            {
                HttpWebRequest httpWReq = (HttpWebRequest)WebRequest.Create(endpoint);

                var postData = postJsonString;

                var data = System.Text.Encoding.UTF8.GetBytes(postData);

                httpWReq.ProtocolVersion = HttpVersion.Version11;
                httpWReq.Method = "POST";
                httpWReq.ContentType = "application/json";
                httpWReq.Accept = "application/json";

                httpWReq.ContentLength = data.Length;
                httpWReq.ReadWriteTimeout = 30000;
                httpWReq.Timeout = 30000;
                using (Stream stream = httpWReq.GetRequestStream())
                {
                    stream.Write(data, 0, data.Length);
                }

                using (var response = (HttpWebResponse)httpWReq.GetResponse())
                using (var reader = new StreamReader(response.GetResponseStream()))
                    return reader.ReadToEnd();
            }
            catch (WebException e)
            {
                var response = e.Response as HttpWebResponse;
                if (response == null)
                    return "Không kết nối được MoMo: " + e.Message;

                using (response)
                {
                    var responseStream = response.GetResponseStream();
                    string responseBody = string.Empty;
                    if (responseStream != null)
                    {
                        using (var reader = new StreamReader(responseStream))
                            responseBody = reader.ReadToEnd();
                    }

                    if (!string.IsNullOrWhiteSpace(responseBody))
                    {
                        // Keep a JSON error intact so the caller can show MoMo's resultCode/message.
                        if (responseBody.TrimStart().StartsWith("{"))
                            return responseBody;

                        if (response.StatusCode == HttpStatusCode.Forbidden)
                            return "MoMo trả HTTP 403 Forbidden. Gateway từ chối yêu cầu; hãy kiểm tra khóa sandbox, chữ ký và quyền tích hợp merchant trên MoMo for Business.";

                        if (responseBody.Length > 600)
                            responseBody = responseBody.Substring(0, 600);

                        return "MoMo trả HTTP " + (int)response.StatusCode + " "
                            + response.StatusDescription + ". " + responseBody;
                    }

                    return "MoMo trả HTTP " + (int)response.StatusCode + " " + response.StatusDescription;
                }
            }
        }

        private bool VerifyMomoSignature(Func<string, string> getValue)
        {
            string secretKey = ConfigurationManager.AppSettings["Momo:SecretKey"];
            string accessKey = ConfigurationManager.AppSettings["Momo:AccessKey"];
            if (string.IsNullOrWhiteSpace(secretKey) || string.IsNullOrWhiteSpace(accessKey))
                return false;

            string rawHash = "accessKey=" + accessKey
                + "&amount=" + getValue("amount")
                + "&extraData=" + getValue("extraData")
                + "&message=" + getValue("message")
                + "&orderId=" + getValue("orderId")
                + "&orderInfo=" + getValue("orderInfo")
                + "&orderType=" + getValue("orderType")
                + "&partnerCode=" + getValue("partnerCode")
                + "&payType=" + getValue("payType")
                + "&requestId=" + getValue("requestId")
                + "&responseTime=" + getValue("responseTime")
                + "&resultCode=" + getValue("resultCode")
                + "&transId=" + getValue("transId");

            var crypto = new MomoSecurity();
            return crypto.verifySHA256(rawHash, secretKey, getValue("signature"));
        }

        private int ParseMomoOrderId(string orderId)
        {
            if (string.IsNullOrWhiteSpace(orderId)) return 0;
            string orderNumber = orderId.Split('_')[0];
            int parsedOrderId;
            return int.TryParse(orderNumber, out parsedOrderId) ? parsedOrderId : 0;
        }

        // Phân biệt nội dung khách nhập với các dấu do hệ thống thêm vào ghi chú.
        private static string LamSachGhiChu(string text)
        {
            return text?.Replace("(Thanh toán qua MoMo)", "Thanh toán qua MoMo")
                .Replace("(Thanh toán MoMo mô phỏng)", "Thanh toán MoMo mô phỏng")
                .Replace("(Mua ngay)", "Mua ngay");
        }

        // IPN và trình duyệt có thể trả kết quả cùng lúc hoặc gửi lại sau khi nhân viên xử lý.
        private bool ChuyenTrangThaiMoMo(int id, bool thanhCong)
        {
            return data.Database.ExecuteSqlCommand(
                "UPDATE dbo.DonHang SET TrangThai=@p0 WHERE MaDonHang=@p1 AND TrangThai=N'Chờ thanh toán MoMo'",
                thanhCong ? "Chờ xác nhận" : "Đã hủy", id) == 1;
        }

        private void GhiNhanKetQuaMoMo(DonHang donHang, bool thanhCong)
        {
            using (var transaction = data.Database.BeginTransaction())
            {
                if (ChuyenTrangThaiMoMo(donHang.MaDonHang, thanhCong) && thanhCong
                    && donHang.MaKhachHang.HasValue && !(donHang.GhiChu ?? "").Contains("(Mua ngay)"))
                {
                    var gioHang = data.GioHangs.Where(g => g.MaKhachHang == donHang.MaKhachHang).ToList();
                    data.GioHangs.RemoveRange(gioHang);
                    data.SaveChanges();
                }
                transaction.Commit();
            }
        }

        [HttpPost]
        [AllowAnonymous]
        public ActionResult SavePayment()
        {
            JObject payload;
            try
            {
                Request.InputStream.Position = 0;
                using (var reader = new StreamReader(Request.InputStream))
                    payload = JObject.Parse(reader.ReadToEnd());
            }
            catch
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Func<string, string> getValue = key => payload[key]?.ToString() ?? string.Empty;
            string partnerCode = ConfigurationManager.AppSettings["Momo:PartnerCode"];
            if (!VerifyMomoSignature(getValue)
                || !string.Equals(getValue("partnerCode"), partnerCode, StringComparison.Ordinal))
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            int maDonHang = ParseMomoOrderId(getValue("orderId"));
            var donHang = data.DonHangs.Find(maDonHang);
            decimal amount;
            if (donHang == null
                || !decimal.TryParse(getValue("amount"), System.Globalization.NumberStyles.Integer,
                    System.Globalization.CultureInfo.InvariantCulture, out amount)
                || amount != Math.Round(donHang.TongTienSauGiam ?? donHang.TongTien ?? 0, MidpointRounding.AwayFromZero))
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            GhiNhanKetQuaMoMo(donHang, getValue("resultCode") == "0");
            return new HttpStatusCodeResult(HttpStatusCode.NoContent);
        }

        public ActionResult ThanhToanMomoSuccess()
        {
            // Lấy tham số trả về từ MoMo
            string errorCode = Request.QueryString["resultCode"] ?? Request.QueryString["errorCode"];
            string orderId = Request.QueryString["orderId"]; // Đây là MaDonHang
            string message = Request.QueryString["message"];

            if (!VerifyMomoSignature(key => key == "resultCode"
                    ? (Request.QueryString["resultCode"] ?? Request.QueryString["errorCode"] ?? string.Empty)
                    : (Request.QueryString[key] ?? string.Empty))
                || !string.Equals(Request.QueryString["partnerCode"],
                    ConfigurationManager.AppSettings["Momo:PartnerCode"], StringComparison.Ordinal))
            {
                TempData["Error"] = "Không xác minh được chữ ký phản hồi từ MoMo.";
                return RedirectToAction("Index", "Home");
            }

            int maDH = ParseMomoOrderId(orderId);
            decimal amount;
            if (maDH == 0 || !decimal.TryParse(Request.QueryString["amount"],
                System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture,
                out amount))
                return RedirectToAction("Index", "Home");

            // Tìm đơn hàng trong DB
            var donHang = data.DonHangs.Find(maDH);
            if (donHang == null
                || amount != Math.Round(donHang.TongTienSauGiam ?? donHang.TongTien ?? 0, MidpointRounding.AwayFromZero))
                return RedirectToAction("Index", "Home");

            GhiNhanKetQuaMoMo(donHang, errorCode == "0");
            data.Entry(donHang).Reload();
            ViewBag.TrangThai = donHang.TrangThai;
            if (errorCode == "0")
            {
                if (donHang.TrangThai == "Chờ xác nhận" && Equals(Session["MaKH"], donHang.MaKhachHang))
                {
                    if ((donHang.GhiChu ?? "").Contains("(Mua ngay)"))
                        Session.Remove("BuyNowItem");
                    else
                        Session["GioHangCount"] = data.GioHangs.Where(g => g.MaKhachHang == donHang.MaKhachHang)
                            .Sum(g => (int?)g.SoLuong) ?? 0;
                }
                ViewBag.Message = "Thanh toán MoMo thành công. Trạng thái đơn hàng: " + donHang.TrangThai;
                ViewBag.IsSuccess = true;
                ViewBag.MaDonHang = maDH;
            }
            else
            {
                ViewBag.Message = "Giao dịch thất bại hoặc đã bị hủy.";
                ViewBag.Description = "Lý do: " + message; // MoMo trả về lý do hủy
                ViewBag.IsSuccess = false;
            }

            return View();
        }
    }
}
