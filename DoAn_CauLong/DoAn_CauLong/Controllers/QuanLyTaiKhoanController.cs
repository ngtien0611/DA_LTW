using DoAn_CauLong.Filters;
using DoAn_CauLong.Models;
using DoAn_CauLong.ViewModels;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Reflection;
using System.Web;
using System.Web.Mvc;

namespace DoAn_CauLong.Controllers
{
    [AdminOnly]
    public class QuanLyTaiKhoanController : Controller
    {
        // GET: QuanLyTaiKhoan
        QLDN_CAULONGEntities data = new QLDN_CAULONGEntities();
        public ActionResult Index()
        {
            var maTaiKhoanHoatDong = data.Database
                .SqlQuery<int>("SELECT MaTaiKhoan FROM dbo.TaiKhoan WHERE ISNULL(TrangThai, 0) = 0")
                .ToList();
            var danhSach = data.TaiKhoans
                       .Where(t => maTaiKhoanHoatDong.Contains(t.MaTaiKhoan))
                       .Include(t => t.PhanQuyen)
                       .Include(t => t.KhachHangs)
                       .OrderBy(t => t.MaQuyen)
                       .ToList();
            return View("Index", danhSach);
        }
        public ActionResult Create()
        {
            ViewBag.MaQuyen = new SelectList(data.PhanQuyens, "MaQuyen", "TenQuyen");
            return View("Create", new TaiKhoanViewModel());
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(TaiKhoanViewModel model)
        {
            ViewBag.MaQuyen = new SelectList(data.PhanQuyens, "MaQuyen", "TenQuyen", model.MaQuyen);

            if (string.IsNullOrWhiteSpace(model.MatKhau))
            {
                ModelState.AddModelError("MatKhau", "Mật khẩu không được để trống khi tạo mới.");
            }

            if (ModelState.IsValid)
            {
                if (data.TaiKhoans.Any(t => t.TenDangNhap == model.TenDangNhap))
                {
                    ModelState.AddModelError("TenDangNhap", "Tên đăng nhập đã tồn tại.");
                    return View("Create", model);
                }
                if (data.TaiKhoans.Any(t => t.Email == model.Email) || data.KhachHangs.Any(k => k.Email == model.Email))
                {
                    ModelState.AddModelError("Email", "Email đã tồn tại.");
                    return View("Create", model);
                }

                using (var transaction = data.Database.BeginTransaction())
                {
                    try
                    {
                        TaiKhoan taiKhoanMoi = new TaiKhoan();
                        taiKhoanMoi.TenDangNhap = model.TenDangNhap;
                        taiKhoanMoi.MatKhau = PasswordHash.Create(model.MatKhau);
                        taiKhoanMoi.Email = model.Email;
                        taiKhoanMoi.MaQuyen = model.MaQuyen;
                        taiKhoanMoi.NgayTao = DateTime.Now;
                        data.TaiKhoans.Add(taiKhoanMoi);
                        data.SaveChanges();

                        KhachHang khachHangMoi = new KhachHang();
                        khachHangMoi.HoTen = model.HoTen;
                        khachHangMoi.Email = model.Email;
                        khachHangMoi.SoDienThoai = model.SoDienThoai;
                        khachHangMoi.DiaChi = model.DiaChi;
                        khachHangMoi.MaTaiKhoan = taiKhoanMoi.MaTaiKhoan;
                        khachHangMoi.NgayTao = DateTime.Now;
                        data.KhachHangs.Add(khachHangMoi);
                        data.SaveChanges();

                        transaction.Commit();
                        TempData["Message"] = "Tạo tài khoản thành công!";
                        return RedirectToAction("Index");
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        ModelState.AddModelError("", "Lỗi khi tạo tài khoản: " + ex.Message);
                    }
                }
            }
            return View("Create", model);
        }
        // GET: QuanLyTaiKhoan/Edit/5
        public ActionResult Edit(int id)
        {
            var taiKhoan = data.TaiKhoans.SqlQuery(
                "SELECT * FROM dbo.TaiKhoan WHERE MaTaiKhoan=@p0 AND TrangThai=0", id).SingleOrDefault();
            if (taiKhoan == null)
            {
                return HttpNotFound();
            }

            var khachHang = data.KhachHangs.FirstOrDefault(k => k.MaTaiKhoan == id);

            TaiKhoanViewModel viewModel = new TaiKhoanViewModel();
            viewModel.MaTaiKhoan = taiKhoan.MaTaiKhoan;
            viewModel.TenDangNhap = taiKhoan.TenDangNhap;
            viewModel.Email = taiKhoan.Email;
            
            viewModel.MaQuyen = taiKhoan.MaQuyen ?? data.PhanQuyens.OrderBy(p => p.MaQuyen).Select(p => p.MaQuyen).FirstOrDefault();

            if (khachHang != null)
            {
                viewModel.HoTen = khachHang.HoTen;
                viewModel.SoDienThoai = khachHang.SoDienThoai;
                viewModel.DiaChi = khachHang.DiaChi;
            }

            ViewBag.MaQuyen = new SelectList(data.PhanQuyens, "MaQuyen", "TenQuyen", viewModel.MaQuyen);
            return View("Edit", viewModel);
        }

        // POST: QuanLyTaiKhoan/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(TaiKhoanViewModel model)
        {
            ViewBag.MaQuyen = new SelectList(data.PhanQuyens, "MaQuyen", "TenQuyen", model.MaQuyen);

            if (data.TaiKhoans.Any(t => t.Email == model.Email && t.MaTaiKhoan != model.MaTaiKhoan) ||
                data.KhachHangs.Any(k => k.Email == model.Email && k.MaTaiKhoan != model.MaTaiKhoan))
            {
                ModelState.AddModelError("Email", "Email này đã được tài khoản khác sử dụng.");
            }

            if (ModelState.IsValid)
            {
                using (var transaction = data.Database.BeginTransaction())
                {
                    try
                    {
                        // A form opened before deletion must not restore personal data.
                        var taiKhoanCanSua = data.TaiKhoans.SqlQuery(
                            "SELECT * FROM dbo.TaiKhoan WITH (UPDLOCK) WHERE MaTaiKhoan=@p0 AND TrangThai=0",
                            model.MaTaiKhoan).SingleOrDefault();
                        if (taiKhoanCanSua == null) return HttpNotFound();
                        if (taiKhoanCanSua.MaQuyen == 1 && (taiKhoanCanSua.Email != model.Email || model.MaQuyen != 1))
                            return new HttpStatusCodeResult(403);
                        taiKhoanCanSua.Email = model.Email;
                        taiKhoanCanSua.MaQuyen = model.MaQuyen;

                        var khachHangCanSua = data.KhachHangs.FirstOrDefault(k => k.MaTaiKhoan == model.MaTaiKhoan);
                        if (khachHangCanSua != null)
                        {
                            khachHangCanSua.HoTen = model.HoTen;
                            khachHangCanSua.Email = model.Email;
                            khachHangCanSua.SoDienThoai = model.SoDienThoai;
                            khachHangCanSua.DiaChi = model.DiaChi;
                        }

                        data.SaveChanges();
                        transaction.Commit();

                        TempData["Message"] = "Cập nhật tài khoản thành công!";
                        return RedirectToAction("Index"); 
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        ModelState.AddModelError("", "Lỗi khi cập nhật: " + ex.Message);
                    }
                }
            }
            return View("Edit", model);
        }

        // GET: QuanLyTaiKhoan/XacNhanXoa/5
        public ActionResult Delete(int id)
        {
            if (id == (int)Session["MaTaiKhoan"]) return new HttpStatusCodeResult(403);
            bool taiKhoanDangHoatDong = data.Database
                .SqlQuery<int>("SELECT COUNT(1) FROM dbo.TaiKhoan WHERE MaTaiKhoan = @p0 AND ISNULL(TrangThai, 0) = 0", id)
                .FirstOrDefault() > 0;
            var taiKhoan = taiKhoanDangHoatDong
                ? data.TaiKhoans
                    .Include(t => t.PhanQuyen)
                    .Include(t => t.KhachHangs)
                    .FirstOrDefault(t => t.MaTaiKhoan == id)
                : null;
            if (taiKhoan == null)
            {
                return HttpNotFound();
            }
            
            return View("Delete", taiKhoan);
        }

        // POST: QuanLyTaiKhoan/XacNhanXoa/5
        [HttpPost, ActionName("XacNhanXoa")]
        [ValidateAntiForgeryToken]
        public ActionResult XacNhanXoa(int id)
        {
            if (id == (int)Session["MaTaiKhoan"]) return new HttpStatusCodeResult(403);

            try
            {
                var disabledPassword = PasswordHash.Create(Guid.NewGuid().ToString("N"));
                using (var tx = data.Database.BeginTransaction())
                {
                    int soDongCapNhat = data.Database.ExecuteSqlCommand(@"
                        UPDATE dbo.TaiKhoan
                        SET TrangThai = 1, EmailDaXacNhan = 0, Email = NULL,
                            TenDangNhap = @p1, MatKhau = @p2
                        WHERE MaTaiKhoan = @p0 AND TrangThai = 0",
                        id, "deleted_" + Guid.NewGuid().ToString("N"), disabledPassword);

                    if (soDongCapNhat != 1)
                    {
                        TempData["Error"] = "Tài khoản không tồn tại hoặc đã bị ẩn.";
                        return RedirectToAction("Index");
                    }

                    // Keep both keys for invoices, order history, reviews and messages.
                    data.Database.ExecuteSqlCommand(@"
                        UPDATE dbo.KhachHang
                        SET HoTen = N'Khách hàng đã xóa', Email = NULL,
                            SoDienThoai = NULL, DiaChi = NULL
                        WHERE MaTaiKhoan = @p0;

                        DELETE g FROM dbo.GioHang AS g
                        JOIN dbo.KhachHang AS k ON k.MaKhachHang = g.MaKhachHang
                        WHERE k.MaTaiKhoan = @p0;

                        DELETE a FROM dbo.DiaChiGiaoHang AS a
                        JOIN dbo.KhachHang AS k ON k.MaKhachHang = a.MaKhachHang
                        WHERE k.MaTaiKhoan = @p0;", id);
                    tx.Commit();
                }
                TempData["Message"] = "Đã xóa tài khoản. Lịch sử đơn hàng được giữ nguyên.";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Account deletion failed: " + ex.GetType().Name);
                TempData["Error"] = "Không thể xóa tài khoản. Vui lòng thử lại.";
            }

            return RedirectToAction("Index");
        }

        private TaiKhoan LayTaiKhoanChoPhepDatLaiMatKhau(int id)
        {
            return data.TaiKhoans.SqlQuery("SELECT * FROM TaiKhoan WHERE MaTaiKhoan=@p0 AND TrangThai=0 AND MaQuyen IN (2,3)", id).SingleOrDefault();
        }

        [HttpGet]
        public ActionResult DatLaiMatKhau(int id)
        {
            var taiKhoanCanDatLai = LayTaiKhoanChoPhepDatLaiMatKhau(id);
            if (taiKhoanCanDatLai == null) return HttpNotFound();
            ViewBag.Target = taiKhoanCanDatLai.TenDangNhap;
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DatLaiMatKhau(int id, string matKhauMoi, string xacNhanMoi)
        {
            var taiKhoanCanDatLai = LayTaiKhoanChoPhepDatLaiMatKhau(id);
            if (taiKhoanCanDatLai == null) return HttpNotFound();
            if (string.IsNullOrWhiteSpace(matKhauMoi) || matKhauMoi.Length < 8 || matKhauMoi.Length > 128 ||
                matKhauMoi != xacNhanMoi)
            {
                ViewBag.Target = taiKhoanCanDatLai.TenDangNhap;
                ModelState.AddModelError("", "Mật khẩu phải có 8–128 ký tự và hai lần nhập phải trùng nhau.");
                return View();
            }
            if (data.Database.ExecuteSqlCommand(@"UPDATE TaiKhoan SET MatKhau=@p0 WHERE MaTaiKhoan=@p1
                AND TrangThai=0 AND MaQuyen IN (2,3) AND MatKhau=@p2",
                PasswordHash.Create(matKhauMoi), id, taiKhoanCanDatLai.MatKhau) != 1) return HttpNotFound();
            TempData["Message"] = "Đã đặt lại mật khẩu cho " + taiKhoanCanDatLai.TenDangNhap;
            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                data.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
