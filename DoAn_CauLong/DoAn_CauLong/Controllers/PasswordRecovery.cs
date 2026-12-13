using DoAn_CauLong.Models;
using System;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;

namespace DoAn_CauLong.Controllers
{
    public partial class TaiKhoanController
    {
        private const string Purpose = "DoAn_CauLong.Reset.v1";
        private static string Setting(string name) => Environment.GetEnvironmentVariable("CAULONG_" + name)
            ?? System.Configuration.ConfigurationManager.AppSettings["CAULONG_" + name];

        private static bool MailConfigured(out Uri origin, out int port)
        {
            origin = null;
            var pickup = Setting("MAIL_PICKUP");
            bool localTest = !string.IsNullOrEmpty(pickup);
            port = 0;
            if (!int.TryParse(Setting("SMTP_PORT") ?? "587", out port) || port < 1 || port > 65535 ||
                !Uri.TryCreate(Setting("PUBLIC_URL"), UriKind.Absolute, out origin) ||
                (origin.Scheme != "https" && !(origin.IsLoopback && origin.Scheme == "http")) ||
                (localTest && !origin.IsLoopback) || string.IsNullOrWhiteSpace(Setting("SMTP_FROM")) ||
                (!localTest && (string.IsNullOrWhiteSpace(Setting("SMTP_HOST")) ||
                    string.IsNullOrWhiteSpace(Setting("SMTP_USER")) || string.IsNullOrEmpty(Setting("SMTP_PASSWORD")))))
                return false;
            return true;
        }

        private static void SendMail(string recipient, string subject, string body, int port)
        {
            var pickup = Setting("MAIL_PICKUP");
            bool localTest = !string.IsNullOrEmpty(pickup);
            using (var message = new MailMessage())
            using (var smtp = new SmtpClient())
            {
                message.From = new MailAddress(Setting("SMTP_FROM"));
                message.To.Add(new MailAddress(recipient));
                message.Subject = subject;
                message.Body = body;
                if (localTest)
                {
                    smtp.DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory;
                    smtp.PickupDirectoryLocation = pickup;
                }
                else
                {
                    smtp.Host = Setting("SMTP_HOST");
                    smtp.Port = port;
                    smtp.EnableSsl = true;
                    smtp.Credentials = new NetworkCredential(Setting("SMTP_USER"), Setting("SMTP_PASSWORD"));
                    smtp.Timeout = 15000;
                }
                smtp.Send(message);
            }
        }

        private static string Stamp(TaiKhoan account)
        {
            using (var sha = SHA256.Create())
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(
                    account.MatKhau + "|" + account.Email + "|" + account.MaQuyen)));
        }

        private TaiKhoan LayTaiKhoanHoatDong(int id)
        {
            return data.TaiKhoans.SqlQuery("SELECT * FROM dbo.TaiKhoan WHERE MaTaiKhoan=@p0 AND TrangThai=0", id).SingleOrDefault();
        }

        [HttpGet]
        public ActionResult QuenMatKhau() => View();

        [HttpPost, ValidateAntiForgeryToken, ActionName("QuenMatKhau")]
        public ActionResult RequestReset(string lienHe)
        {
            string contact = (lienHe ?? "").Trim();
            string phone = contact.Replace(" ", "").Replace("-", "").Replace(".", "");
            if (phone.StartsWith("+84")) phone = "0" + phone.Substring(3);
            bool byEmail = contact.Contains("@");
            if (contact.Length > 100 || !(byEmail
                ? new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(contact)
                : System.Text.RegularExpressions.Regex.IsMatch(phone, "^0[0-9]{9}$")))
            {
                ModelState.AddModelError("", "Hãy nhập email hoặc số điện thoại hợp lệ.");
                return View();
            }

            Uri origin;
            int port;
            if (!MailConfigured(out origin, out port))
            {
                ModelState.AddModelError("", "Dịch vụ gửi email chưa được cấu hình. Vui lòng liên hệ quản trị viên.");
                return View();
            }

            ViewBag.Sent = true;
            var cache = HttpRuntime.Cache;
            if (cache.Add("reset-ip:" + Request.UserHostAddress, true, null, DateTime.UtcNow.AddSeconds(10),
                System.Web.Caching.Cache.NoSlidingExpiration, System.Web.Caching.CacheItemPriority.Normal, null) != null)
                return View();

            var ids = data.Database.SqlQuery<int>(byEmail
                ? "SELECT MaTaiKhoan FROM TaiKhoan WHERE TrangThai=0 AND Email=@p0"
                : @"SELECT DISTINCT t.MaTaiKhoan FROM TaiKhoan t JOIN KhachHang k ON t.MaTaiKhoan=k.MaTaiKhoan
                    WHERE t.TrangThai=0 AND REPLACE(REPLACE(REPLACE(REPLACE(k.SoDienThoai,' ',''),'-',''),'.',''),'+84','0')=@p0",
                byEmail ? contact : phone).Take(2).ToList();
            var taiKhoan = ids.Count == 1 ? LayTaiKhoanHoatDong(ids[0]) : null;
            if (taiKhoan == null || string.IsNullOrWhiteSpace(taiKhoan.Email) ||
                cache.Add("reset-user:" + taiKhoan.MaTaiKhoan, true, null, DateTime.UtcNow.AddMinutes(1),
                System.Web.Caching.Cache.NoSlidingExpiration, System.Web.Caching.CacheItemPriority.Normal, null) != null)
                return View();

            var payload = taiKhoan.MaTaiKhoan + "|" + DateTime.UtcNow.AddMinutes(15).Ticks + "|" + Stamp(taiKhoan);
            var token = HttpServerUtility.UrlTokenEncode(MachineKey.Protect(Encoding.UTF8.GetBytes(payload), Purpose));
            var link = origin.AbsoluteUri.TrimEnd('/') + "/TaiKhoan/DatLaiMatKhau?token=" + token;
            var recipient = taiKhoan.Email;
            System.Web.Hosting.HostingEnvironment.QueueBackgroundWorkItem(cancellation =>
            {
                try
                {
                    SendMail(recipient, "Đặt lại mật khẩu cửa hàng cầu lông",
                        "Dùng liên kết sau trong 15 phút để đặt lại mật khẩu.\r\n\r\n" + link +
                        "\r\n\r\nNếu bạn không yêu cầu đổi mật khẩu, hãy bỏ qua email này.", port);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError("Password reset mail failed: " + ex.GetType().Name);
                }
            });
            return View();
        }

        private TaiKhoan ReadToken(string token)
        {
            Response.Cache.SetNoStore();
            Response.Headers["Referrer-Policy"] = "no-referrer";
            if (string.IsNullOrEmpty(token) || token.Length > 1024) return null;
            try
            {
                var bytes = HttpServerUtility.UrlTokenDecode(token);
                if (bytes == null) return null;
                var plain = MachineKey.Unprotect(bytes, Purpose);
                if (plain == null) return null;
                var parts = Encoding.UTF8.GetString(plain).Split('|');
                int id;
                long expires;
                if (parts.Length != 3 || !int.TryParse(parts[0], out id) ||
                    !long.TryParse(parts[1], out expires) || expires <= DateTime.UtcNow.Ticks) return null;
                var taiKhoan = LayTaiKhoanHoatDong(id);
                return taiKhoan != null && Stamp(taiKhoan) == parts[2] ? taiKhoan : null;
            }
            catch (CryptographicException) { return null; }
            catch (FormatException) { return null; }
            catch (ArgumentException) { return null; }
        }

        [HttpGet]
        public ActionResult DatLaiMatKhau(string token)
        {
            ViewBag.Token = ReadToken(token) == null ? null : token;
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DatLaiMatKhau(string token, string matKhauMoi, string xacNhanMoi)
        {
            var taiKhoan = ReadToken(token);
            if (taiKhoan == null) return View();
            if (string.IsNullOrWhiteSpace(matKhauMoi) || matKhauMoi.Length < 8 || matKhauMoi.Length > 128 ||
                matKhauMoi != xacNhanMoi)
            {
                ViewBag.Token = token;
                ModelState.AddModelError("", "Mật khẩu phải có 8–128 ký tự và hai lần nhập phải trùng nhau.");
                return View();
            }
            // The old hash is also the version for concurrent redemption attempts.
            if (data.Database.ExecuteSqlCommand(@"UPDATE TaiKhoan SET MatKhau=@p0 WHERE MaTaiKhoan=@p1
                AND TrangThai=0 AND MatKhau=@p2 AND Email=@p3 AND MaQuyen=@p4",
                PasswordHash.Create(matKhauMoi), taiKhoan.MaTaiKhoan, taiKhoan.MatKhau, taiKhoan.Email, taiKhoan.MaQuyen) != 1)
                return View();
            Session.Clear();
            TempData["ResetSuccess"] = "Đã đổi mật khẩu. Hãy đăng nhập bằng mật khẩu mới.";
            return RedirectToAction("DangNhap");
        }
    }
}
