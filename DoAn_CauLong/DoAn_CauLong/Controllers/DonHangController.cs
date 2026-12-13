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

        private int GetMaKhachHangFromSession()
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
                        KhachHang newKh = new KhachHang();
                        newKh.MaTaiKhoan = maTaiKhoan;
                        newKh.HoTen = taiKhoan.TenDangNhap;
                        newKh.Email = taiKhoan.Email;
                        newKh.SoDienThoai = "0000000000";
                        newKh.DiaChi = "Tại cửa hàng";
                        newKh.NgayTao = DateTime.Now;

                        data.KhachHangs.Add(newKh);
                        data.SaveChanges();

                        Session["HoTen"] = newKh.HoTen;
                        return newKh.MaKhachHang;
                    }
                }
            }
            return -1;
        }


        // HIỂN THỊ TRANG THANH TOÁN

        [CheckLogin]
        public ActionResult Checkout(bool fromCart = false)
        {
            int maKhachHang = GetMaKhachHangFromSession();
            if (maKhachHang == -1)
            {
                return RedirectToAction("DangNhap", "TaiKhoan");
            }

            var khachHang = data.KhachHangs.Find(maKhachHang);

            // Người dùng chủ động thanh toán giỏ hàng thì không dùng dữ liệu Mua ngay
            // còn sót trong session từ lần xem sản phẩm trước.
            if (fromCart) Session.Remove("BuyNowItem");
            var buyNow = Session["BuyNowItem"] as CartItemViewModel;
            // Lấy giỏ hàng kèm theo thông tin Khuyến Mãi để tính toán
            var cartRawItems = data.GioHangs
                .Where(g => g.MaKhachHang == maKhachHang)
                .Include(g => g.ChiTietSanPham)
                .Include(g => g.ChiTietSanPham.SanPham)
                .Include(g => g.ChiTietSanPham.SanPham.KhuyenMai) // <--- Include bảng Khuyến Mãi
                .Include(g => g.ChiTietSanPham.MauSac)
                .Include(g => g.ChiTietSanPham.Size)
                .ToList();

            if (buyNow != null)
            {
                cartRawItems = new List<GioHang> { new GioHang { MaKhachHang = maKhachHang, MaChiTietSanPham = buyNow.MaChiTietSanPham, SoLuong = buyNow.SoLuong,
                    ChiTietSanPham = data.ChiTietSanPhams.Include(c => c.SanPham).Include(c => c.SanPham.KhuyenMai).Include(c => c.MauSac).Include(c => c.Size).FirstOrDefault(c => c.MaChiTiet == buyNow.MaChiTietSanPham) } };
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
            int customerId = GetMaKhachHangFromSession();
            if (customerId == -1) return RedirectToAction("DangNhap", "TaiKhoan");
            ViewBag.ReturnToCheckout = returnToCheckout;
            return View(LayDiaChiGiaoHang(customerId));
        }

        [HttpPost, CheckLogin, ValidateAntiForgeryToken]
        public ActionResult LuuDiaChi(string HoTen, string SoDienThoai, string DiaChi, bool returnToCheckout = false)
        {
            int maKhachHang = GetMaKhachHangFromSession();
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
            int maKhachHang = GetMaKhachHangFromSession();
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
            int maKhachHang = GetMaKhachHangFromSession();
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
            int maKhachHang = GetMaKhachHangFromSession();
            if (maKhachHang == -1) return RedirectToAction("DangNhap", "TaiKhoan");

            // Lấy giỏ hàng (Code cũ của bạn)
            var buyNow = Session["BuyNowItem"] as CartItemViewModel;
            var cartItems = data.GioHangs.Where(g => g.MaKhachHang == maKhachHang)
                                .Include(g => g.ChiTietSanPham).Include(g => g.ChiTietSanPham.SanPham)
                                .Include(g => g.ChiTietSanPham.SanPham.KhuyenMai).ToList();
            if (buyNow != null)
            {
                var variant = data.ChiTietSanPhams.Include(c => c.SanPham).Include(c => c.SanPham.KhuyenMai).FirstOrDefault(c => c.MaChiTiet == buyNow.MaChiTietSanPham);
                cartItems = variant == null ? new List<GioHang>() : new List<GioHang> { new GioHang { MaKhachHang = maKhachHang, MaChiTietSanPham = buyNow.MaChiTietSanPham, SoLuong = buyNow.SoLuong, ChiTietSanPham = variant } };
            }

            if (!cartItems.Any())
            {
                TempData["Error"] = "Giỏ hàng của bạn trống.";
                return RedirectToAction("ViewCart", "Home");
            }

            if (cartItems.Any(item => item.ChiTietSanPham?.SanPham?.TrangThai == true))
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
                        foreach (var item in cartItems)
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

                        int newMaDonHang = (int)maDHParam.Value;
                        decimal tongTienDonHang = 0;

                        // 3. LƯU CHI TIẾT
                        foreach (var item in cartItems)
                        {
                            decimal giaDaGiam = TinhGiaBanThucTe(item.ChiTietSanPham);
                            var chiTietDH = new ChiTietDonHang { MaDonHang = newMaDonHang, MaChiTietSanPham = item.MaChiTietSanPham, SoLuong = item.SoLuong, DonGia = giaDaGiam, ThanhTien = (item.SoLuong ?? 0) * giaDaGiam };
                            data.ChiTietDonHangs.Add(chiTietDH);
                            tongTienDonHang += chiTietDH.ThanhTien ?? 0;
                        }

                        // 4. UPDATE TỔNG TIỀN & XÓA GIỎ
                        var newOrder = data.DonHangs.Find(newMaDonHang);
                        if (newOrder != null) { newOrder.TongTien = tongTienDonHang; newOrder.TongTienSauGiam = tongTienDonHang; data.Entry(newOrder).State = EntityState.Modified; }
                        if (buyNow == null) data.GioHangs.RemoveRange(cartItems);

                        // 5. SAVE & COMMIT
                        data.SaveChanges();
                        transaction.Commit();

                        success = true; // Đánh dấu thành công để thoát vòng lặp
                        if (buyNow != null) Session.Remove("BuyNowItem");
                        else Session["GioHangCount"] = 0;
                        TempData["Success"] = "Đặt hàng thành công! Đơn hàng #" + newMaDonHang;
                        if (thanhToanQR) Session["QrOrderId"] = newMaDonHang;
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
            int maKhachHang = GetMaKhachHangFromSession();
            if (maKhachHang == -1) return RedirectToAction("DangNhap", "TaiKhoan");
            if (!(Session["QrOrderId"] is int)) return RedirectToAction("Index");
            int orderId = (int)Session["QrOrderId"];
            var order = data.DonHangs.FirstOrDefault(d => d.MaDonHang == orderId && d.MaKhachHang == maKhachHang);
            if (order == null) return RedirectToAction("Index");
            // VietQR Quick Link nhận mã BIN chính thức của Agribank (970405).
            ViewBag.QrUrl = "https://img.vietqr.io/image/970405-0967118278-qr_only.png?amount="
                + ((long)Math.Round(order.TongTienSauGiam ?? order.TongTien ?? 0, MidpointRounding.AwayFromZero))
                + "&addInfo=" + HttpUtility.UrlEncode("DH" + order.MaDonHang)
                + "&accountName=" + HttpUtility.UrlEncode("NGUYEN DUC TRI");
            return View(order);
        }


        [CheckLogin]
        public ActionResult Index()
        {
            int maKhachHang = GetMaKhachHangFromSession();
            if (maKhachHang == -1)
            {
                return RedirectToAction("DangNhap", "TaiKhoan");
            }

            var orders = data.DonHangs
                             .Include(d => d.KhachHang)
                             .Where(d => d.MaKhachHang == maKhachHang)
                             .OrderByDescending(d => d.NgayDat)
                             .ToList();

            ViewBag.DaDanhGiaDonHangs = data.Database.SqlQuery<int>(
                "SELECT DISTINCT MaDonHang FROM PhanHoi WHERE MaKhachHang = @MaKH AND MaDonHang IS NOT NULL",
                new System.Data.SqlClient.SqlParameter("@MaKH", maKhachHang)).ToList();
            return View(orders);
        }

        [CheckLogin]
        public ActionResult Details(int id)
        {
            int maKhachHang = GetMaKhachHangFromSession();
            if (maKhachHang == -1)
            {
                return RedirectToAction("DangNhap", "TaiKhoan");
            }

            var order = data.DonHangs
                .Include(d => d.KhachHang)
                .Include(d => d.ChiTietDonHangs.Select(ct => ct.ChiTietSanPham.SanPham))
                .Include(d => d.ChiTietDonHangs.Select(ct => ct.ChiTietSanPham.MauSac))
                .Include(d => d.ChiTietDonHangs.Select(ct => ct.ChiTietSanPham.Size))
                .FirstOrDefault(d => d.MaDonHang == id && d.MaKhachHang == maKhachHang);

            if (order == null)
            {
                TempData["Error"] = "Không tìm thấy đơn hàng.";
                return RedirectToAction("Index");
            }

            ViewBag.DaDanhGiaDonHang = data.Database.SqlQuery<int>(
                "SELECT COUNT(1) FROM PhanHoi WHERE MaDonHang = @MaDonHang AND MaKhachHang = @MaKH",
                new System.Data.SqlClient.SqlParameter("@MaDonHang", id),
                new System.Data.SqlClient.SqlParameter("@MaKH", maKhachHang)).Single() > 0;
            return View(order);
        }

        [HttpPost]
        [CheckLogin]
        [ValidateAntiForgeryToken]
        public ActionResult HuyDonHang(int id)
        {
            int maKhachHang = GetMaKhachHangFromSession();
            if (maKhachHang == -1) return RedirectToAction("DangNhap", "TaiKhoan");

            using (var transaction = data.Database.BeginTransaction())
            {
                try
                {
                    var order = data.DonHangs.FirstOrDefault(d => d.MaDonHang == id && d.MaKhachHang == maKhachHang);
                    if (order == null)
                    {
                        TempData["Error"] = "Không tìm thấy đơn hàng.";
                        return RedirectToAction("Index");
                    }

                    if (order.TrangThai != "Chờ xác nhận")
                    {
                        TempData["Error"] = "Đơn hàng đang xử lý, không thể hủy.";
                        return RedirectToAction("Index");
                    }

                    order.TrangThai = "Yêu cầu hủy";
                    order.GhiChu = (order.GhiChu ?? "") + "\n[Lý do yêu cầu hủy] Khách hàng gửi yêu cầu hủy đơn.";
                    data.Entry(order).State = EntityState.Modified;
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
            int maKhachHang = GetMaKhachHangFromSession();
            if (maKhachHang == -1) return RedirectToAction("DangNhap", "TaiKhoan");
            if (string.IsNullOrWhiteSpace(lyDo)) { TempData["Error"] = "Vui lòng chọn lý do hủy đơn."; return RedirectToAction("Details", new { id }); }
            var order = data.DonHangs.FirstOrDefault(d => d.MaDonHang == id && d.MaKhachHang == maKhachHang);
            if (order == null) return HttpNotFound();
            if (order.TrangThai != "Chờ xác nhận") { TempData["Error"] = "Chỉ có thể yêu cầu hủy đơn đang chờ xác nhận."; return RedirectToAction("Details", new { id }); }
            order.GhiChu = (order.GhiChu ?? "") + "\n[Lý do yêu cầu hủy] " + lyDo.Trim();
            order.TrangThai = "Yêu cầu hủy";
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
            int maKhachHang = GetMaKhachHangFromSession();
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
            var buyNow = Session["BuyNowItem"] as CartItemViewModel;
            var cartItems = data.GioHangs
                .Where(g => g.MaKhachHang == maKhachHang)
                .Include(g => g.ChiTietSanPham)
                .Include(g => g.ChiTietSanPham.SanPham)
                .Include(g => g.ChiTietSanPham.SanPham.KhuyenMai) // QUAN TRỌNG: Include Khuyến mãi
                .ToList();

            if (buyNow != null)
            {
                var variant = data.ChiTietSanPhams
                    .Include(c => c.SanPham)
                    .Include(c => c.SanPham.KhuyenMai)
                    .FirstOrDefault(c => c.MaChiTiet == buyNow.MaChiTietSanPham);
                cartItems = variant == null
                    ? new List<GioHang>()
                    : new List<GioHang> { new GioHang
                    {
                        MaKhachHang = maKhachHang,
                        MaChiTietSanPham = buyNow.MaChiTietSanPham,
                        SoLuong = buyNow.SoLuong,
                        ChiTietSanPham = variant
                    } };
            }

            if (!cartItems.Any())
            {
                TempData["Error"] = "Không có sản phẩm hợp lệ để thanh toán. Vui lòng kiểm tra lại giỏ hàng.";
                return RedirectToAction("Checkout");
            }

            if (cartItems.Any(item => item.ChiTietSanPham?.SanPham?.TrangThai == true))
            {
                TempData["Error"] = "Đơn hàng có sản phẩm đã ngừng kinh doanh, không thể thanh toán.";
                return RedirectToAction("ViewCart", "Home");
            }

            // 3. Tính tổng tiền dựa trên GIÁ THỰC TẾ (đã trừ khuyến mãi)
            decimal total = 0;
            foreach (var item in cartItems)
            {
                decimal giaDaGiam = TinhGiaBanThucTe(item.ChiTietSanPham);
                total += giaDaGiam * (item.SoLuong ?? 0);
            }

            // MoMo yêu cầu số tiền là string số nguyên (VND)
            string amount = ((long)Math.Round(total, MidpointRounding.AwayFromZero))
                .ToString(System.Globalization.CultureInfo.InvariantCulture);

            // 4. TẠO ĐƠN HÀNG "TẠM" VÀO DB (Trạng thái chờ thanh toán)
            // Ta cần ID đơn hàng để gửi sang MoMo
            int newMaDonHang = 0;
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
                        new System.Data.SqlClient.SqlParameter("@GhiChu", (GhiChu ?? string.Empty)
                            + (useDemoMode ? " (Thanh toán MoMo mô phỏng)" : " (Thanh toán qua MoMo)")
                            + (buyNow != null ? " (Mua ngay)" : string.Empty)),
                        maDHParam
                    );

                    newMaDonHang = (int)maDHParam.Value;

                    // Lưu chi tiết đơn hàng
                    foreach (var item in cartItems)
                    {
                        decimal giaDaGiam = TinhGiaBanThucTe(item.ChiTietSanPham);
                        var chiTietDH = new ChiTietDonHang
                        {
                            MaDonHang = newMaDonHang,
                            MaChiTietSanPham = item.MaChiTietSanPham,
                            SoLuong = item.SoLuong,
                            DonGia = giaDaGiam,
                            ThanhTien = (item.SoLuong ?? 0) * giaDaGiam
                        };
                        data.ChiTietDonHangs.Add(chiTietDH);
                    }

                    // Cập nhật tổng tiền
                    var newOrder = data.DonHangs.Find(newMaDonHang);
                    newOrder.TongTien = total;
                    newOrder.TongTienSauGiam = total;
                    // Đánh dấu trạng thái là Đang chờ thanh toán MoMo (hoặc bạn có thể thêm cột StatusPayment riêng)
                    newOrder.TrangThai = "Chờ thanh toán MoMo";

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
                return RedirectToAction("MoMoDemo", new { id = newMaDonHang });
            }

            // 5. Cấu hình MoMo
            string orderInfo = "Thanh toan don hang #" + newMaDonHang;
            string requestType = "captureWallet";

            // QUAN TRỌNG: Dùng Mã Đơn Hàng vừa tạo làm OrderId của MoMo
            string orderId = newMaDonHang.ToString() + "_" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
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
                var tempOrder = data.DonHangs.Find(newMaDonHang);
                if (tempOrder != null)
                {
                    tempOrder.TrangThai = "Đã hủy (MoMo lỗi)";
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
                var tempOrder = data.DonHangs.Find(newMaDonHang);
                if (tempOrder != null)
                {
                    tempOrder.TrangThai = "Đã hủy (MoMo lỗi)";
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

            int maKhachHang = GetMaKhachHangFromSession();
            var order = data.DonHangs.FirstOrDefault(d => d.MaDonHang == id
                && d.MaKhachHang == maKhachHang
                && d.TrangThai == "Chờ thanh toán MoMo"
                && d.GhiChu.Contains("(Thanh toán MoMo mô phỏng)"));

            if (order == null)
            {
                TempData["Error"] = "Không tìm thấy đơn hàng mô phỏng đang chờ thanh toán.";
                return RedirectToAction("Index");
            }

            string qrPayload = "MOMO DEMO PAYMENT|PARTNER=BUSINESS DEMO|ORDER=" + order.MaDonHang
                + "|AMOUNT=" + Math.Round(order.TongTienSauGiam ?? order.TongTien ?? 0,
                    MidpointRounding.AwayFromZero).ToString(System.Globalization.CultureInfo.InvariantCulture)
                + "|NO REAL PAYMENT";
            var qrGenerator = new QRCodeGenerator();
            var qrData = qrGenerator.CreateQrCode(qrPayload, QRCodeGenerator.ECCLevel.H);
            var qrCode = new PngByteQRCode(qrData);
            ViewBag.QrImageBase64 = Convert.ToBase64String(qrCode.GetGraphic(8));

            return View(order);
        }

        [HttpPost]
        [CheckLogin]
        [ValidateAntiForgeryToken]
        public ActionResult ConfirmMoMoDemo(int id)
        {
            int maKhachHang = GetMaKhachHangFromSession();
            var order = data.DonHangs
                .Include(d => d.ChiTietDonHangs.Select(ct => ct.ChiTietSanPham))
                .FirstOrDefault(d => d.MaDonHang == id
                    && d.MaKhachHang == maKhachHang
                    && d.TrangThai == "Chờ thanh toán MoMo"
                    && d.GhiChu.Contains("(Thanh toán MoMo mô phỏng)"));

            if (order == null)
            {
                TempData["Error"] = "Đơn hàng mô phỏng không hợp lệ hoặc đã được xử lý.";
                return RedirectToAction("Index");
            }

            using (var transaction = data.Database.BeginTransaction())
            {
                try
                {
                    foreach (var item in order.ChiTietDonHangs)
                    {
                        var variant = item.ChiTietSanPham;
                        if (variant == null || (variant.SoLuongTon ?? 0) < (item.SoLuong ?? 0))
                            throw new InvalidOperationException("Sản phẩm không đủ tồn kho để xác nhận đơn hàng.");

                        variant.SoLuongTon = (variant.SoLuongTon ?? 0) - (item.SoLuong ?? 0);
                    }

                    order.TrangThai = "Đã thanh toán MoMo (mô phỏng)";
                    if (order.GhiChu == null || !order.GhiChu.Contains("(Mua ngay)"))
                    {
                        var cartItems = data.GioHangs.Where(g => g.MaKhachHang == maKhachHang).ToList();
                        data.GioHangs.RemoveRange(cartItems);
                    }
                    data.SaveChanges();
                    transaction.Commit();

                    if (order.GhiChu == null || !order.GhiChu.Contains("(Mua ngay)"))
                        Session["GioHangCount"] = 0;
                    else
                        Session.Remove("BuyNowItem");
                    TempData["Success"] = "Thanh toán MoMo mô phỏng thành công. Không có tiền thật được trừ.";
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
            int maKhachHang = GetMaKhachHangFromSession();
            var order = data.DonHangs.FirstOrDefault(d => d.MaDonHang == id
                && d.MaKhachHang == maKhachHang
                && d.TrangThai == "Chờ thanh toán MoMo"
                && d.GhiChu.Contains("(Thanh toán MoMo mô phỏng)"));

            if (order != null)
            {
                order.TrangThai = "Đã hủy (MoMo mô phỏng)";
                data.SaveChanges();
            }

            return order != null && order.GhiChu != null && order.GhiChu.Contains("(Mua ngay)")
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
            var order = data.DonHangs.Find(maDonHang);
            decimal amount;
            if (order == null
                || !decimal.TryParse(getValue("amount"), System.Globalization.NumberStyles.Integer,
                    System.Globalization.CultureInfo.InvariantCulture, out amount)
                || amount != Math.Round(order.TongTienSauGiam ?? order.TongTien ?? 0, MidpointRounding.AwayFromZero))
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            if (getValue("resultCode") == "0" && order.TrangThai != "Đã thanh toán bằng MoMo")
            {
                order.TrangThai = "Đã thanh toán bằng MoMo";
                var cartItems = data.GioHangs.Where(g => g.MaKhachHang == order.MaKhachHang).ToList();
                data.GioHangs.RemoveRange(cartItems);
                data.SaveChanges();
            }
            else if (getValue("resultCode") != "0" && order.TrangThai == "Chờ thanh toán MoMo")
            {
                order.TrangThai = "Thanh toán MoMo thất bại";
                data.SaveChanges();
            }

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
            var order = data.DonHangs.Find(maDH);
            if (order == null
                || amount != Math.Round(order.TongTienSauGiam ?? order.TongTien ?? 0, MidpointRounding.AwayFromZero))
                return RedirectToAction("Index", "Home");

            // TRƯỜNG HỢP 1: THANH TOÁN THÀNH CÔNG
            if (errorCode == "0")
            {
                if (order != null)
                {
                    order.TrangThai = "Đã thanh toán bằng MoMo";
                    data.Entry(order).State = EntityState.Modified;

                    // Mua ngay không dùng giỏ, nên giữ nguyên giỏ hàng hiện có.
                    bool isBuyNow = order.GhiChu != null && order.GhiChu.Contains("(Mua ngay)");
                    if (order.MaKhachHang != null && !isBuyNow)
                    {
                        var cartItems = data.GioHangs.Where(g => g.MaKhachHang == order.MaKhachHang).ToList();
                        data.GioHangs.RemoveRange(cartItems);
                    }

                    data.SaveChanges();
                    if (isBuyNow)
                        Session.Remove("BuyNowItem");
                    else
                        Session["GioHangCount"] = 0;

                    ViewBag.Message = "Giao dịch thành công!";
                    ViewBag.IsSuccess = true;
                    ViewBag.MaDonHang = maDH;
                }
            }
            // TRƯỜNG HỢP 2: KHÁCH HÀNG HỦY HOẶC THANH TOÁN THẤT BẠI
            else
            {
                if (order != null)
                {
                    // Cập nhật trạng thái đơn hàng là Đã hủy (hoặc Chờ thanh toán lại tùy logic của bạn)
                    order.TrangThai = "Đã hủy (Thanh toán thất bại)";
                    data.Entry(order).State = EntityState.Modified;
                    data.SaveChanges();
                }

                ViewBag.Message = "Giao dịch thất bại hoặc đã bị hủy.";
                ViewBag.Description = "Lý do: " + message; // MoMo trả về lý do hủy
                ViewBag.IsSuccess = false;
            }

            return View();
        }
    }
}
