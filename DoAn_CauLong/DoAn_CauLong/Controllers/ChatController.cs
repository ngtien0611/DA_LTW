using DoAn_CauLong.Filters;
using DoAn_CauLong.Models;
using DoAn_CauLong.ViewModels;
using System;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Mvc;

namespace DoAn_CauLong.Controllers
{
    public class ChatController : Controller
    {
        private readonly QLDN_CAULONGEntities data = new QLDN_CAULONGEntities();

        [CheckLogin]
        public ActionResult Index() { return View(); }

        [CheckAdmin]
        public ActionResult NhanVien()
        {
            ViewBag.KhachHang = data.Database.SqlQuery<int>("SELECT DISTINCT MaTaiKhoanKhachHang FROM TinNhan ORDER BY MaTaiKhoanKhachHang").ToList();
            return View();
        }

        [CheckLogin]
        public ActionResult Messages(int? khachHang = null, long after = 0)
        {
            int accountId = (int)Session["MaTaiKhoan"];
            bool staff = IsStaff();
            int customerId = staff ? (khachHang ?? 0) : accountId;
            if (staff && customerId == 0) return Json(new TinNhanViewModel[0], JsonRequestBehavior.AllowGet);
            var result = data.Database.SqlQuery<TinNhanViewModel>(
                "SELECT MaTinNhan, MaTaiKhoanGui, LaNhanVien, NoiDung, NgayGui FROM TinNhan WHERE MaTaiKhoanKhachHang=@Customer AND MaTinNhan>@After ORDER BY MaTinNhan",
                new SqlParameter("@Customer", customerId), new SqlParameter("@After", after)).ToList();
            return Json(result, JsonRequestBehavior.AllowGet);
        }

        [HttpPost, CheckLogin, ValidateAntiForgeryToken]
        public ActionResult Send(int? khachHang, string noiDung)
        {
            int sender = (int)Session["MaTaiKhoan"];
            bool staff = IsStaff();
            int customerId = staff ? (khachHang ?? 0) : sender;
            if (staff && customerId == 0) return new HttpStatusCodeResult(400);
            if (string.IsNullOrWhiteSpace(noiDung) || noiDung.Trim().Length > 2000) return new HttpStatusCodeResult(400);
            if (!staff && !data.KhachHangs.Any(k => k.MaTaiKhoan == sender)) return new HttpStatusCodeResult(403);
            if (staff && !data.Database.SqlQuery<int>("SELECT COUNT(1) FROM TaiKhoan WHERE MaTaiKhoan=@Id AND MaQuyen IN (1,2)", new SqlParameter("@Id", sender)).Any()) return new HttpStatusCodeResult(403);
            data.Database.ExecuteSqlCommand("INSERT INTO TinNhan (MaTaiKhoanKhachHang, MaTaiKhoanGui, LaNhanVien, NoiDung) VALUES (@Customer,@Sender,@Staff,@Text)",
                new SqlParameter("@Customer", customerId), new SqlParameter("@Sender", sender), new SqlParameter("@Staff", staff), new SqlParameter("@Text", noiDung.Trim()));
            return new HttpStatusCodeResult(204);
        }

        private bool IsStaff() { var role = Session["MaQuyen"]; return role is int && ((int)role == 1 || (int)role == 2); }
        protected override void Dispose(bool disposing) { if (disposing) data.Dispose(); base.Dispose(disposing); }
    }
}
