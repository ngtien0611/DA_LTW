using DoAn_CauLong.Models;
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Web;
using System.Web.Caching;
using System.Web.Mvc;

namespace DoAn_CauLong.Controllers
{
    public partial class TaiKhoanController
    {
        private const string RegistrationKey = "PendingRegistration";

        [Serializable]
        private sealed class PendingRegistration
        {
            public string Name, Username, Email, Password, Code;
            public DateTime Expires, NextSend;
            public int Attempts;
        }

        private static string TaoMaOTP()
        {
            var bytes = new byte[4];
            using (var rng = RandomNumberGenerator.Create())
            {
                uint value;
                do
                {
                    rng.GetBytes(bytes);
                    value = BitConverter.ToUInt32(bytes, 0);
                } while (value >= 4294000000u);
                return (value % 1000000).ToString("D6");
            }
        }

        private bool GuiMaOTP(PendingRegistration pending)
        {
            Uri origin;
            int port;
            if (!MailConfigured(out origin, out port))
            {
                ModelState.AddModelError("", "Chưa thể gửi mã xác nhận. Vui lòng liên hệ quản trị viên.");
                return false;
            }

            string key = "registration:" + pending.Email.ToLowerInvariant();
            if (pending.NextSend > DateTime.UtcNow ||
                HttpRuntime.Cache.Add(key, true, null, DateTime.UtcNow.AddSeconds(60),
                    Cache.NoSlidingExpiration, CacheItemPriority.Normal, null) != null)
            {
                ModelState.AddModelError("", "Vui lòng chờ 60 giây kể từ lần gửi trước để yêu cầu mã mới.");
                return false;
            }

            var code = TaoMaOTP();
            try
            {
                SendMail(pending.Email, "Xác nhận đăng ký cửa hàng cầu lông",
                    "Mã xác nhận đăng ký của bạn là " + code +
                    ". Mã có hiệu lực 5 phút. Không chia sẻ mã với người khác. Nếu bạn không đăng ký, hãy bỏ qua thư này.", port);
            }
            catch (Exception ex)
            {
                HttpRuntime.Cache.Remove(key);
                System.Diagnostics.Trace.TraceError("Registration mail failed: " + ex.GetType().Name);
                ModelState.AddModelError("", "Không gửi được mã xác nhận. Hãy kiểm tra email và thử lại.");
                return false;
            }
            pending.Code = code;
            pending.Attempts = 0;
            pending.Expires = DateTime.UtcNow.AddMinutes(5);
            pending.NextSend = DateTime.UtcNow.AddSeconds(60);
            return true;
        }

        private ActionResult HienThiTrangXacNhan(PendingRegistration pending)
        {
            if (pending == null)
            {
                TempData["RegistrationError"] = "Phiên xác nhận đã kết thúc. Vui lòng đăng ký lại.";
                return RedirectToAction("DangKy");
            }
            ViewBag.Email = pending.Email;
            ViewBag.WaitSeconds = Math.Max(0, (int)Math.Ceiling((pending.NextSend - DateTime.UtcNow).TotalSeconds));
            return View("XacNhanEmail");
        }

        [HttpGet]
        public ActionResult XacNhanEmail()
        {
            return HienThiTrangXacNhan(Session[RegistrationKey] as PendingRegistration);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult GuiLaiMa()
        {
            var pending = Session[RegistrationKey] as PendingRegistration;
            if (pending == null || !GuiMaOTP(pending)) return HienThiTrangXacNhan(pending);
            TempData["CodeSent"] = "Đã gửi mã mới. Mã trước đó đã hết hiệu lực.";
            return RedirectToAction("XacNhanEmail");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult XacNhanEmail(string maOTP)
        {
            var pending = Session[RegistrationKey] as PendingRegistration;
            if (pending == null) return HienThiTrangXacNhan(null);
            if (pending.Expires <= DateTime.UtcNow || pending.Attempts >= 5)
            {
                ModelState.AddModelError("", "Mã đã hết hiệu lực. Hãy yêu cầu mã mới.");
                return HienThiTrangXacNhan(pending);
            }
            if (pending.Code != maOTP?.Trim())
            {
                pending.Attempts++;
                ModelState.AddModelError("", pending.Attempts >= 5
                    ? "Bạn đã nhập sai 5 lần. Hãy yêu cầu mã mới."
                    : "Mã không đúng. Bạn còn " + (5 - pending.Attempts) + " lần thử.");
                return HienThiTrangXacNhan(pending);
            }

            TaiKhoan taiKhoanMoi;
            KhachHang khachHangMoi;
            try
            {
                using (var tx = data.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
                {
                    if (data.TaiKhoans.Any(t => t.TenDangNhap == pending.Username || t.Email == pending.Email) ||
                        data.KhachHangs.Any(k => k.Email == pending.Email))
                    {
                        Session.Remove(RegistrationKey);
                        TempData["RegistrationError"] = "Tên đăng nhập hoặc email đã được sử dụng. Hãy đăng ký lại.";
                        return RedirectToAction("DangKy");
                    }
                    data.Database.ExecuteSqlCommand("EXEC ThemTaiKhoanMoi @p0, @p1, @p2",
                        pending.Username, pending.Password, pending.Email);
                    taiKhoanMoi = data.TaiKhoans.Single(t => t.TenDangNhap == pending.Username);
                    khachHangMoi = new KhachHang
                    {
                        HoTen = pending.Name,
                        Email = pending.Email,
                        MaTaiKhoan = taiKhoanMoi.MaTaiKhoan,
                        NgayTao = DateTime.Now
                    };
                    data.KhachHangs.Add(khachHangMoi);
                    data.SaveChanges();
                    tx.Commit();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Registration failed: " + ex.GetType().Name);
                ModelState.AddModelError("", "Chưa lưu được tài khoản. Vui lòng thử lại.");
                return HienThiTrangXacNhan(pending);
            }

            Session.Clear();
            Session["PasswordVersion"] = taiKhoanMoi.MatKhau;
            Session["MaKH"] = khachHangMoi.MaKhachHang;
            Session["MaTaiKhoan"] = taiKhoanMoi.MaTaiKhoan;
            Session["TenDangNhap"] = taiKhoanMoi.TenDangNhap;
            Session["MaQuyen"] = taiKhoanMoi.MaQuyen;
            Session["HoTen"] = khachHangMoi.HoTen;
            Session["GioHangCount"] = 0;
            return RedirectToAction("Index", "Home");
        }
    }
}
