using DoAn_CauLong.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Web;
using System.Web.Mvc;

namespace DoAn_CauLong.Controllers
{
    public partial class TaiKhoanController : Controller
    {
        QLDN_CAULONGEntities data = new QLDN_CAULONGEntities();

        
        public ActionResult DangNhap(string returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
     
        public ActionResult DangNhap(string TenDangNhap, string MatKhau, string returnUrl)
        {
            if (ModelState.IsValid)
            {
                // Chi tai khoan chua bi khoa moi duoc dang nhap.
                var taiKhoan = data.TaiKhoans.SqlQuery(
                    "SELECT MaTaiKhoan, TenDangNhap, MatKhau, Email, MaQuyen, NgayTao FROM dbo.TaiKhoan WHERE TenDangNhap = @p0 AND ISNULL(TrangThai, 0) = 0 AND EmailDaXacNhan=1",
                    TenDangNhap ?? "").FirstOrDefault();

                if (taiKhoan != null && PasswordHash.Verify(MatKhau, taiKhoan.MatKhau))
                {
                    Session.Clear();
                    Session["PasswordVersion"] = taiKhoan.MatKhau;
                    Session["MaTaiKhoan"] = taiKhoan.MaTaiKhoan;
                    Session["TenDangNhap"] = taiKhoan.TenDangNhap;
                    Session["MaQuyen"] = taiKhoan.MaQuyen;

                    var khachHang = data.KhachHangs.FirstOrDefault(k => k.MaTaiKhoan == taiKhoan.MaTaiKhoan);

                    if (khachHang != null && !string.IsNullOrEmpty(khachHang.HoTen))
                    {
                        Session["MaKH"] = khachHang.MaKhachHang; // kiểm tra mã khách hàng-vừa thêm từ Vĩ
                        Session["HoTen"] = khachHang.HoTen; // Dùng Họ Tên
                    }
                    else
                    {
                        Session["HoTen"] = taiKhoan.TenDangNhap;
                    }

                    
                    int soLuongGioHang = 0;
                    if (khachHang != null)
                    {
                        // Đếm tổng số lượng sản phẩm trong giỏ của khách hàng
                        soLuongGioHang = data.GioHangs
                .Where(g => g.MaKhachHang == khachHang.MaKhachHang && !g.ChiTietSanPham.SanPham.TrangThai)
                .Sum(g => (int?)g.SoLuong) ?? 0;
                    }
                    Session["GioHangCount"] = soLuongGioHang;


                 
                    if (Url.IsLocalUrl(returnUrl))
                    {
                        return Redirect(returnUrl);
                    }
                    else
                    {
                        return RedirectToAction("Index", "Home");
                    }
                }
                else
                {
                    ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng, hoặc tài khoản đã bị khóa.");
                }
            }

            // Nếu đăng nhập thất bại, gửi lại returnUrl
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        public ActionResult DangKy()
        {
            return View();
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DangKy(string HoTen, string TenDangNhap, string MatKhau, string Email, string XacNhanMatKhau)
        {
            if (ModelState.IsValid)
            {
                if (string.IsNullOrWhiteSpace(MatKhau) || MatKhau != XacNhanMatKhau)
                {
                    ModelState.AddModelError("", "Xác nhận mật khẩu không khớp.");
                    return View();
                }

                Email = Email?.Trim();
                TenDangNhap = TenDangNhap?.Trim();
                HoTen = HoTen?.Trim();
                if (string.IsNullOrWhiteSpace(HoTen) || HoTen.Length > 100 ||
                    string.IsNullOrWhiteSpace(TenDangNhap) || TenDangNhap.Length > 50 ||
                    Email?.Length > 100)
                {
                    ModelState.AddModelError("", "Kiểm tra lại họ tên, tên đăng nhập và email.");
                    return View();
                }
                if (string.IsNullOrWhiteSpace(Email) || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(Email))
                {
                    ModelState.AddModelError("", "Email không hợp lệ.");
                    return View();
                }
                var emailLower = Email.ToLower();
                var trungTenDangNhap = data.TaiKhoans.Any(t => t.TenDangNhap == TenDangNhap);
                var trungEmailTaiKhoan = data.TaiKhoans.Any(t => t.Email != null && t.Email.ToLower() == emailLower);
                var trungEmailKhachHang = data.KhachHangs.Any(k => k.Email != null && k.Email.ToLower() == emailLower);

                if (trungTenDangNhap)
                {
                    ModelState.AddModelError("", "Tên đăng nhập đã tồn tại.");
                    return View();
                }
                if (trungEmailTaiKhoan || trungEmailKhachHang)
                {
                    ModelState.AddModelError("", "Email đã được sử dụng.");
                    return View();
                }

                var pending = new PendingRegistration
                {
                    Name = HoTen,
                    Username = TenDangNhap,
                    Email = Email,
                    Password = PasswordHash.Create(MatKhau)
                };
                if (!GuiMaOTP(pending)) return View();
                Session[RegistrationKey] = pending;
                return RedirectToAction("XacNhanEmail");
            }
            return View();
        }

        public ActionResult DangXuat()
        {
            Session.Clear();
            Session.Abandon(); // Đảm bảo xóa sạch Session
            return RedirectToAction("Index", "Home");
        }

        // Thêm hàm Dispose để giải phóng DbContext
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                data.Dispose();
            }
            base.Dispose(disposing);
        }

        [CheckLogin]
        public ActionResult DoiMatKhau()
        {
            return View();
        }

        [HttpPost]
        [CheckLogin]
        [ValidateAntiForgeryToken]
        public ActionResult DoiMatKhau(string matKhauCu, string matKhauMoi, string xacNhanMoi)
        {
            if (matKhauMoi != xacNhanMoi)
            {
                ModelState.AddModelError("", "Mật khẩu mới không khớp.");
                return View();
            }

            var taiKhoan = LayTaiKhoanHoatDong((int)Session["MaTaiKhoan"]);
            if (taiKhoan != null && PasswordHash.Verify(matKhauCu, taiKhoan.MatKhau))
            {
                if (string.IsNullOrWhiteSpace(matKhauMoi) || matKhauMoi.Length < 8 || matKhauMoi.Length > 128)
                {
                    ModelState.AddModelError("", "Mật khẩu mới phải có 8–128 ký tự.");
                    return View();
                }
                var hash = PasswordHash.Create(matKhauMoi);
                if (data.Database.ExecuteSqlCommand("UPDATE TaiKhoan SET MatKhau=@p0 WHERE MaTaiKhoan=@p1 AND MatKhau=@p2 AND TrangThai=0",
                    hash, taiKhoan.MaTaiKhoan, taiKhoan.MatKhau) != 1) return RedirectToAction("DangXuat");
                Session["PasswordVersion"] = hash;
                TempData["Success"] = "Đổi mật khẩu thành công!";
                return RedirectToAction("Index", "Home");
            }
            else
            {
                // Mật khẩu cũ sai
                ModelState.AddModelError("", "Mật khẩu cũ không chính xác.");
                return View();
            }
        }
        [CheckLogin]
        public ActionResult ThongTin()
        {
            int maTaiKhoan = (int)Session["MaTaiKhoan"];

            // Lấy thông tin khách hàng
            var khachHang = data.KhachHangs.FirstOrDefault(k => k.MaTaiKhoan == maTaiKhoan);

            if (khachHang == null)
            {
                // Nếu là Admin/NV, chuyển họ về trang chủ
                TempData["Error"] = "Tài khoản của bạn là tài khoản quản trị, không có thông tin khách hàng.";
                return RedirectToAction("Index", "Home");
            }

            // Gửi model KhachHang sang View
            return View(khachHang);
        }
    }
}
