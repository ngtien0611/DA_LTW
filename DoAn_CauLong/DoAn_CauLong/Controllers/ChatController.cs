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
            int maTaiKhoan = (int)Session["MaTaiKhoan"];
            bool coQuyenHoTro = CoQuyenHoTro();
            int maTaiKhoanKhachHang = coQuyenHoTro ? (khachHang ?? 0) : maTaiKhoan;
            if (coQuyenHoTro && maTaiKhoanKhachHang == 0) return Json(new TinNhanViewModel[0], JsonRequestBehavior.AllowGet);
            Response.Cache.SetNoStore();
            if (!coQuyenHoTro)
            {
                long mocAn = data.Database.SqlQuery<long>(
                    "SELECT ISNULL(DaAnDenMaTinNhan, 0) FROM dbo.TaiKhoan WHERE MaTaiKhoan=@p0",
                    maTaiKhoan).Single();
                after = Math.Max(after, mocAn);
                Response.Headers["X-Chat-Cleared-Through"] = mocAn.ToString();
            }
            var result = data.Database.SqlQuery<TinNhanViewModel>(
                "SELECT MaTinNhan, MaTaiKhoanGui, LaNhanVien, NoiDung, NgayGui FROM TinNhan WHERE MaTaiKhoanKhachHang=@Customer AND MaTinNhan>@After ORDER BY MaTinNhan",
                new SqlParameter("@Customer", maTaiKhoanKhachHang), new SqlParameter("@After", after)).ToList();
            return Json(result, JsonRequestBehavior.AllowGet);
        }

        [HttpPost, CheckLogin, ValidateAntiForgeryToken]
        public ActionResult XoaChat(long? denMaTinNhan)
        {
            if (!Equals(Session["MaQuyen"], 3)) return new HttpStatusCodeResult(403);
            if (!denMaTinNhan.HasValue || denMaTinNhan.Value <= 0) return new HttpStatusCodeResult(400);

            // Chỉ ẩn đến tin đã hiển thị, giữ lại tin mới đến trong lúc xác nhận.
            int updated = data.Database.ExecuteSqlCommand(@"
                UPDATE dbo.TaiKhoan SET DaAnDenMaTinNhan = @p1
                WHERE MaTaiKhoan = @p0 AND MaQuyen = 3 AND TrangThai = 0
                  AND ISNULL(DaAnDenMaTinNhan, 0) < @p1
                  AND EXISTS (SELECT 1 FROM dbo.TinNhan
                              WHERE MaTaiKhoanKhachHang = @p0 AND MaTinNhan = @p1)",
                (int)Session["MaTaiKhoan"], denMaTinNhan.Value);
            return new HttpStatusCodeResult(updated == 1 ? 204 : 409);
        }

        [HttpPost, CheckLogin, ValidateAntiForgeryToken]
        public ActionResult Send(int? khachHang, string noiDung)
        {
            int maNguoiGui = (int)Session["MaTaiKhoan"];
            bool coQuyenHoTro = CoQuyenHoTro();
            int maTaiKhoanKhachHang = coQuyenHoTro ? (khachHang ?? 0) : maNguoiGui;
            if (coQuyenHoTro && maTaiKhoanKhachHang == 0) return new HttpStatusCodeResult(400);
            if (string.IsNullOrWhiteSpace(noiDung) || noiDung.Trim().Length > 2000) return new HttpStatusCodeResult(400);
            if (!coQuyenHoTro && !data.KhachHangs.Any(k => k.MaTaiKhoan == maNguoiGui)) return new HttpStatusCodeResult(403);
            if (coQuyenHoTro && !data.Database.SqlQuery<int>("SELECT COUNT(1) FROM TaiKhoan WHERE MaTaiKhoan=@Id AND MaQuyen IN (1,2)", new SqlParameter("@Id", maNguoiGui)).Any()) return new HttpStatusCodeResult(403);
            data.Database.ExecuteSqlCommand("INSERT INTO TinNhan (MaTaiKhoanKhachHang, MaTaiKhoanGui, LaNhanVien, NoiDung) VALUES (@Customer,@Sender,@Staff,@Text)",
                new SqlParameter("@Customer", maTaiKhoanKhachHang), new SqlParameter("@Sender", maNguoiGui), new SqlParameter("@Staff", coQuyenHoTro), new SqlParameter("@Text", noiDung.Trim()));
            return new HttpStatusCodeResult(204);
        }

        private bool CoQuyenHoTro() { var maQuyen = Session["MaQuyen"]; return maQuyen is int && ((int)maQuyen == 1 || (int)maQuyen == 2); }
        protected override void Dispose(bool disposing) { if (disposing) data.Dispose(); base.Dispose(disposing); }
    }
}
