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
            // Tai khoan co TrangThai = 1 van duoc giu trong DB de bao toan du lieu lien quan.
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

            if (string.IsNullOrEmpty(model.MatKhau))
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
                        TaiKhoan newTk = new TaiKhoan();
                        newTk.TenDangNhap = model.TenDangNhap;
                        newTk.MatKhau = model.MatKhau;
                        newTk.Email = model.Email;
                        newTk.MaQuyen = model.MaQuyen;
                        newTk.NgayTao = DateTime.Now;
                        data.TaiKhoans.Add(newTk);
                        data.SaveChanges();

                        KhachHang newKh = new KhachHang();
                        newKh.HoTen = model.HoTen;
                        newKh.Email = model.Email;
                        newKh.SoDienThoai = model.SoDienThoai;
                        newKh.DiaChi = model.DiaChi;
                        newKh.MaTaiKhoan = newTk.MaTaiKhoan;
                        newKh.NgayTao = DateTime.Now;
                        data.KhachHangs.Add(newKh);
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
            var taiKhoan = data.TaiKhoans.Find(id);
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

            
            viewModel.MatKhau = taiKhoan.MatKhau;
            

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
                        var tkToUpdate = data.TaiKhoans.Find(model.MaTaiKhoan);
                        tkToUpdate.Email = model.Email;
                        tkToUpdate.MaQuyen = model.MaQuyen;

                       
                        tkToUpdate.MatKhau = model.MatKhau;
                        

                        var khToUpdate = data.KhachHangs.FirstOrDefault(k => k.MaTaiKhoan == model.MaTaiKhoan);
                        if (khToUpdate != null)
                        {
                            khToUpdate.HoTen = model.HoTen;
                            khToUpdate.Email = model.Email;
                            khToUpdate.SoDienThoai = model.SoDienThoai;
                            khToUpdate.DiaChi = model.DiaChi;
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
            try
            {
                // Khoa tai khoan thay vi xoa KhachHang/TaiKhoan, giu nguyen don hang,
                // gio hang, danh gia, tin nhan va dia chi giao hang.
                int affected = data.Database.ExecuteSqlCommand(
                    "UPDATE dbo.TaiKhoan SET TrangThai = 1 WHERE MaTaiKhoan = @p0 AND ISNULL(TrangThai, 0) = 0",
                    id);

                if (affected == 0)
                {
                    TempData["Error"] = "Tài khoản không tồn tại hoặc đã được ẩn trước đó.";
                }
                else
                {
                    TempData["Message"] = "Đã xóa tài khoản khỏi hệ thống. Dữ liệu liên quan được giữ nguyên.";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi khi xóa tài khoản: " + ex.Message;
            }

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
