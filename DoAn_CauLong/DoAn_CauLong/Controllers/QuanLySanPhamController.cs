using DoAn_CauLong.Filters;
using DoAn_CauLong.Models;
using DoAn_CauLong.ViewModels;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;

namespace DoAn_CauLong.Controllers
{
    [AdminOnly]
    public class QuanLySanPhamController : Controller
    {
        QLDN_CAULONGEntities data = new QLDN_CAULONGEntities();

        // GET: QuanLySanPham
        public ActionResult Index()
        {

            var sanPhams = data.SanPhams.Include(s => s.LoaiSanPham).Include(s => s.Hang).OrderByDescending(s => s.NgayTao).ToList();
            return View(sanPhams);
        }


        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            // Tải tất cả dữ liệu liên quan mà View Details cần
            SanPham sanPham = data.SanPhams
                .Include(s => s.Hang)
                .Include(s => s.LoaiSanPham)
                .Include(s => s.NhaCungCap)
                .Include(s => s.KhuyenMai)
                .Include(s => s.ChiTietSanPhams)
                .Include(s => s.ChiTietSanPhams.Select(ct => ct.MauSac))
                .Include(s => s.ChiTietSanPhams.Select(ct => ct.Size))
                .FirstOrDefault(s => s.MaSanPham == id);

            if (sanPham == null)
            {
                return HttpNotFound();
            }

            return View(sanPham);
        }

        // GET: QuanLySanPham/Create
        public ActionResult Create()
        {

            ViewBag.MaLoai = new SelectList(data.LoaiSanPhams, "MaLoai", "TenLoai");
            ViewBag.MaNhaCungCap = new SelectList(data.NhaCungCaps, "MaNhaCungCap", "TenNhaCungCap");
            ViewBag.MaHang = new SelectList(data.Hangs, "MaHang", "TenHang");
            ViewBag.MaKhuyenMai = new SelectList(data.KhuyenMais, "MaKhuyenMai", "TenChuongTrinh");
            NapDanhSachBienThe();

            return View();
        }

        // POST: QuanLySanPham/Create
        // POST: QuanLySanPham/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ValidateInput(false)]
        public ActionResult Create([Bind(Include = "TenSanPham,MoTa,GiaGoc,MaLoai,MaNhaCungCap,MaHang,MaKhuyenMai,CoSize,CoMau")] SanPham sanPham, HttpPostedFileBase HinhAnhUpload, decimal? GiaBan, int? SoLuongTon, string SKU, int? MaMau, int? MaSize, HttpPostedFileBase HinhAnhBienTheUpload)
        {
            GiaBan = GiaBan ?? sanPham.GiaGoc;
            SoLuongTon = SoLuongTon ?? 0;

            if (GiaBan < 0)
                ModelState.AddModelError("GiaBan", "Giá bán không được nhỏ hơn 0.");
            if (SoLuongTon < 0)
                ModelState.AddModelError("SoLuongTon", "Số lượng tồn không được nhỏ hơn 0.");
            if (sanPham.CoMau.GetValueOrDefault() && !MaMau.HasValue)
                ModelState.AddModelError("MaMau", "Hãy chọn màu cho biến thể đầu tiên.");
            if (sanPham.CoSize.GetValueOrDefault() && !MaSize.HasValue)
                ModelState.AddModelError("MaSize", "Hãy chọn size cho biến thể đầu tiên.");

            if (ModelState.IsValid)
            {
                string fileName = "";
                if (HinhAnhUpload != null && HinhAnhUpload.ContentLength > 0)
                {
                    fileName = Path.GetFileName(HinhAnhUpload.FileName);
                    string path = Path.Combine(Server.MapPath("~/Content/Images"), fileName);
                    HinhAnhUpload.SaveAs(path);
                }
                sanPham.HinhAnhDaiDien = fileName;

                using (var transaction = data.Database.BeginTransaction())
                {
                    data.SanPhams.Add(sanPham);
                    data.SaveChanges();

                    string sku = string.IsNullOrWhiteSpace(SKU) ? "SP-" + sanPham.MaSanPham + "-01" : SKU.Trim();
                    if (data.ChiTietSanPhams.Any(ct => ct.SKU == sku))
                    {
                        transaction.Rollback();
                        ModelState.AddModelError("SKU", "SKU đã tồn tại. Hãy nhập mã khác.");
                    }
                    else
                    {
                        string anhBienThe = sanPham.HinhAnhDaiDien;
                        if (HinhAnhBienTheUpload != null && HinhAnhBienTheUpload.ContentLength > 0)
                        {
                            anhBienThe = LuuAnhSanPham(HinhAnhBienTheUpload);
                        }

                        data.ChiTietSanPhams.Add(new ChiTietSanPham
                        {
                            MaSanPham = sanPham.MaSanPham,
                            MaMau = MaMau,
                            MaSize = MaSize,
                            GiaBan = GiaBan,
                            SoLuongTon = SoLuongTon,
                            SKU = sku,
                            HinhAnh = anhBienThe
                        });
                        data.SaveChanges();
                        transaction.Commit();
                        return RedirectToAction("Details", new { id = sanPham.MaSanPham });
                    }
                }
            }

            ViewBag.MaLoai = new SelectList(data.LoaiSanPhams, "MaLoai", "TenLoai", sanPham.MaLoai);
            ViewBag.MaNhaCungCap = new SelectList(data.NhaCungCaps, "MaNhaCungCap", "TenNhaCungCap", sanPham.MaNhaCungCap);
            ViewBag.MaHang = new SelectList(data.Hangs, "MaHang", "TenHang", sanPham.MaHang);
            ViewBag.MaKhuyenMai = new SelectList(data.KhuyenMais, "MaKhuyenMai", "TenChuongTrinh", sanPham.MaKhuyenMai);
            NapDanhSachBienThe(MaMau, MaSize);

            return View(sanPham);
        }

        // GET: QuanLySanPham/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }


            SanPham sanPham = data.SanPhams.Find(id);
            if (sanPham == null)
            {
                return HttpNotFound();
            }


            ViewBag.MaLoai = new SelectList(data.LoaiSanPhams, "MaLoai", "TenLoai", sanPham.MaLoai);
            ViewBag.MaNhaCungCap = new SelectList(data.NhaCungCaps, "MaNhaCungCap", "TenNhaCungCap", sanPham.MaNhaCungCap);
            ViewBag.MaHang = new SelectList(data.Hangs, "MaHang", "TenHang", sanPham.MaHang);
            ViewBag.MaKhuyenMai = new SelectList(data.KhuyenMais, "MaKhuyenMai", "TenChuongTrinh", sanPham.MaKhuyenMai);

            return View(sanPham);
        }

        // POST: QuanLySanPham/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ValidateInput(false)]
        public ActionResult Edit([Bind(Include = "MaSanPham,TenSanPham,MoTa,GiaGoc,HinhAnhDaiDien,MaLoai,MaNhaCungCap,MaHang,MaKhuyenMai,CoSize,CoMau,NgayTao")] SanPham sanPham, HttpPostedFileBase HinhAnhUpload)
        {
            if (ModelState.IsValid)
            {
                var sanPhamHienTai = data.SanPhams.AsNoTracking()
                    .FirstOrDefault(sp => sp.MaSanPham == sanPham.MaSanPham);
                if (sanPhamHienTai == null) return HttpNotFound();

                string anhMoiDaLuu = null;
                try
                {
                    // Trạng thái ẩn chỉ được thay đổi bằng chức năng xóa/khôi phục.
                    sanPham.TrangThai = sanPhamHienTai.TrangThai;

                    // Giữ ảnh đang dùng nếu người dùng không chọn ảnh thay thế.
                    sanPham.HinhAnhDaiDien = sanPhamHienTai.HinhAnhDaiDien;

                    if (HinhAnhUpload != null && HinhAnhUpload.ContentLength > 0)
                    {
                        string extension = Path.GetExtension(HinhAnhUpload.FileName);
                        string fileName = "product_" + Guid.NewGuid().ToString("N") + extension;
                        string imageDirectory = Server.MapPath("~/Content/Images");
                        Directory.CreateDirectory(imageDirectory);
                        string newImagePath = Path.Combine(imageDirectory, fileName);
                        anhMoiDaLuu = newImagePath;
                        HinhAnhUpload.SaveAs(newImagePath);
                        sanPham.HinhAnhDaiDien = fileName;
                    }

                    data.Entry(sanPham).State = EntityState.Modified;
                    data.SaveChanges();
                    return RedirectToAction("Index");
                }
                catch (Exception)
                {
                    // Nếu cập nhật DB lỗi, bỏ file mới để không làm mồ côi ảnh; ảnh cũ vẫn còn nguyên.
                    try
                    {
                        if (!string.IsNullOrEmpty(anhMoiDaLuu) && System.IO.File.Exists(anhMoiDaLuu))
                            System.IO.File.Delete(anhMoiDaLuu);
                    }
                    catch { /* Giữ lỗi lưu DB là lỗi chính; file ảnh cũ vẫn không bị xóa. */ }

                    sanPham.HinhAnhDaiDien = sanPhamHienTai.HinhAnhDaiDien;
                    ModelState.AddModelError("", "Không thể lưu sản phẩm. Ảnh hiện tại vẫn được giữ nguyên.");
                }
            }

            // Nếu ModelState không hợp lệ, tải lại DropDownList cho View
            ViewBag.MaLoai = new SelectList(data.LoaiSanPhams, "MaLoai", "TenLoai", sanPham.MaLoai);
            ViewBag.MaNhaCungCap = new SelectList(data.NhaCungCaps, "MaNhaCungCap", "TenNhaCungCap", sanPham.MaNhaCungCap);
            ViewBag.MaHang = new SelectList(data.Hangs, "MaHang", "TenHang", sanPham.MaHang);
            ViewBag.MaKhuyenMai = new SelectList(data.KhuyenMais, "MaKhuyenMai", "TenChuongTrinh", sanPham.MaKhuyenMai);

            return View(sanPham);
        }

        // Thêm biến thể màu/size, giá bán và tồn kho cho sản phẩm.
        public ActionResult CreateChiTiet(int? maSanPham)
        {
            if (!maSanPham.HasValue)
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var sanPham = data.SanPhams.Find(maSanPham.Value);
            if (sanPham == null)
                return HttpNotFound();

            ViewBag.TenSanPham = sanPham.TenSanPham;
            NapDanhSachBienThe();
            return View(new ChiTietSanPham { MaSanPham = sanPham.MaSanPham, GiaBan = sanPham.GiaGoc, SoLuongTon = 0 });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateChiTiet(int MaSanPham, int? MaMau, int? MaSize, decimal? GiaBan, int? SoLuongTon, string SKU, HttpPostedFileBase HinhAnhUpload)
        {
            var sanPham = data.SanPhams.Find(MaSanPham);
            if (sanPham == null)
                return HttpNotFound();

            GiaBan = GiaBan ?? sanPham.GiaGoc;
            SoLuongTon = SoLuongTon ?? 0;
            if (!GiaBan.HasValue || GiaBan < 0)
                ModelState.AddModelError("GiaBan", "Giá bán phải lớn hơn hoặc bằng 0.");
            if (SoLuongTon < 0)
                ModelState.AddModelError("SoLuongTon", "Số lượng tồn không được nhỏ hơn 0.");

            string sku = string.IsNullOrWhiteSpace(SKU)
                ? "SP-" + MaSanPham + "-" + (data.ChiTietSanPhams.Count(ct => ct.MaSanPham == MaSanPham) + 1).ToString("D2")
                : SKU.Trim();
            if (data.ChiTietSanPhams.Any(ct => ct.SKU == sku))
                ModelState.AddModelError("SKU", "SKU đã tồn tại. Hãy nhập mã khác.");

            if (ModelState.IsValid)
            {
                string hinhAnh = sanPham.HinhAnhDaiDien;
                if (HinhAnhUpload != null && HinhAnhUpload.ContentLength > 0)
                    hinhAnh = LuuAnhSanPham(HinhAnhUpload);

                data.ChiTietSanPhams.Add(new ChiTietSanPham
                {
                    MaSanPham = MaSanPham,
                    MaMau = MaMau,
                    MaSize = MaSize,
                    GiaBan = GiaBan,
                    SoLuongTon = SoLuongTon,
                    SKU = sku,
                    HinhAnh = hinhAnh
                });
                data.SaveChanges();
                return RedirectToAction("Details", new { id = MaSanPham });
            }

            ViewBag.TenSanPham = sanPham.TenSanPham;
            NapDanhSachBienThe(MaMau, MaSize);
            return View(new ChiTietSanPham { MaSanPham = MaSanPham, MaMau = MaMau, MaSize = MaSize, GiaBan = GiaBan, SoLuongTon = SoLuongTon, SKU = SKU });
        }

        public ActionResult EditChiTiet(int? id)
        {
            if (!id.HasValue)
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var chiTiet = data.ChiTietSanPhams.Include(ct => ct.SanPham).FirstOrDefault(ct => ct.MaChiTiet == id.Value);
            if (chiTiet == null)
                return HttpNotFound();

            ViewBag.TenSanPham = chiTiet.SanPham?.TenSanPham;
            NapDanhSachBienThe(chiTiet.MaMau, chiTiet.MaSize);
            return View(chiTiet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditChiTiet([Bind(Include = "MaChiTiet,MaMau,MaSize,GiaBan,SoLuongTon,SKU")] ChiTietSanPham model, HttpPostedFileBase HinhAnhUpload)
        {
            var chiTiet = data.ChiTietSanPhams.Include(ct => ct.SanPham).FirstOrDefault(ct => ct.MaChiTiet == model.MaChiTiet);
            if (chiTiet == null)
                return HttpNotFound();

            if (!model.GiaBan.HasValue || model.GiaBan < 0)
                ModelState.AddModelError("GiaBan", "Giá bán phải lớn hơn hoặc bằng 0.");
            if (!model.SoLuongTon.HasValue || model.SoLuongTon < 0)
                ModelState.AddModelError("SoLuongTon", "Số lượng tồn phải lớn hơn hoặc bằng 0.");
            if (string.IsNullOrWhiteSpace(model.SKU))
                ModelState.AddModelError("SKU", "SKU không được để trống.");
            else if (data.ChiTietSanPhams.Any(ct => ct.MaChiTiet != model.MaChiTiet && ct.SKU == model.SKU.Trim()))
                ModelState.AddModelError("SKU", "SKU đã tồn tại. Hãy nhập mã khác.");

            if (ModelState.IsValid)
            {
                chiTiet.MaMau = model.MaMau;
                chiTiet.MaSize = model.MaSize;
                chiTiet.GiaBan = model.GiaBan;
                chiTiet.SoLuongTon = model.SoLuongTon;
                chiTiet.SKU = model.SKU.Trim();
                if (HinhAnhUpload != null && HinhAnhUpload.ContentLength > 0)
                    chiTiet.HinhAnh = LuuAnhSanPham(HinhAnhUpload);

                data.SaveChanges();
                return RedirectToAction("Details", new { id = chiTiet.MaSanPham });
            }

            model.MaSanPham = chiTiet.MaSanPham;
            model.SanPham = chiTiet.SanPham;
            ViewBag.TenSanPham = chiTiet.SanPham?.TenSanPham;
            NapDanhSachBienThe(model.MaMau, model.MaSize);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteChiTiet(int id)
        {
            var chiTiet = data.ChiTietSanPhams.Find(id);
            if (chiTiet == null)
                return HttpNotFound();

            int maSanPham = chiTiet.MaSanPham ?? 0;
            bool daDuocDatHang = data.ChiTietDonHangs.Any(ct => ct.MaChiTietSanPham == id);
            bool dangNamTrongGioHang = data.GioHangs.Any(g => g.MaChiTietSanPham == id);
            bool laBienTheCuoi = data.ChiTietSanPhams.Count(ct => ct.MaSanPham == maSanPham) <= 1;

            if (daDuocDatHang || dangNamTrongGioHang || laBienTheCuoi)
            {
                TempData["ThongBaoBienThe"] = laBienTheCuoi
                    ? "Sản phẩm cần còn ít nhất một biến thể. Hãy thêm biến thể khác trước khi xóa biến thể cuối."
                    : "Không thể xóa biến thể đã có trong giỏ hàng hoặc đơn hàng.";
            }
            else
            {
                data.ChiTietSanPhams.Remove(chiTiet);
                data.SaveChanges();
                TempData["ThongBaoBienThe"] = "Đã xóa biến thể sản phẩm.";
            }

            return RedirectToAction("Details", new { id = maSanPham });
        }

        // GET: QuanLySanPham/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            // Tải thông tin liên quan để hiển thị trên trang xác nhận xóa
            SanPham sanPham = data.SanPhams
                .Include(s => s.LoaiSanPham)
                .Include(s => s.Hang)
                .Include(s => s.NhaCungCap)
                .FirstOrDefault(s => s.MaSanPham == id);

            if (sanPham == null)
            {
                return HttpNotFound();
            }

            return View(sanPham);
        }

        // POST: QuanLySanPham/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            SanPham sanPham = data.SanPhams.Find(id);
            if (sanPham == null)
                return HttpNotFound();

            sanPham.TrangThai = true;
            data.SaveChanges();
            TempData["ThongBaoXoaSanPham"] = "Đã xóa sản phẩm.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult KhoiPhuc(int id)
        {
            var sanPham = data.SanPhams.Find(id);
            if (sanPham == null)
                return HttpNotFound();

            sanPham.TrangThai = false;
            data.SaveChanges();
            TempData["ThongBaoXoaSanPham"] = "Đã khôi phục sản phẩm và hiển thị lại trên cửa hàng.";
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




        public ActionResult Dashboard(int? nam)
        {
            // Nếu không truyền năm, tự động tìm năm gần nhất có dữ liệu
            int namHienTai;
            if (nam.HasValue)
            {
                namHienTai = nam.Value;
            }
            else
            {
                // Lấy năm mới nhất có đơn đã ghi nhận doanh thu trong DB
                var namCoDuLieu = data.Database.SqlQuery<int>(
                    @"SELECT TOP 1 YEAR(NgayDat) FROM DonHang
                      WHERE TrangThai IN (N'Đã hoàn thành', N'Đã thanh toán bằng MoMo', N'Đã thanh toán MoMo', N'Đã thanh toán MoMo (mô phỏng)')
                      ORDER BY NgayDat DESC"
                ).FirstOrDefault();

                namHienTai = namCoDuLieu > 0 ? namCoDuLieu : DateTime.Now.Year;
            }

            // Lấy danh sách các năm có dữ liệu để hiển thị bộ chọn năm
            var danhSachNam = data.Database.SqlQuery<int>(
                @"SELECT DISTINCT YEAR(NgayDat) FROM DonHang
                  WHERE TrangThai IN (N'Đã hoàn thành', N'Đã thanh toán bằng MoMo', N'Đã thanh toán MoMo', N'Đã thanh toán MoMo (mô phỏng)')
                  ORDER BY 1 DESC"
            ).ToList();

            // 1. Doanh thu theo năm (trả về 1 record)
            var doanhThuNam = data.Database.SqlQuery<DoanhThuNamViewModel>(
                "EXEC ThongKeDoanhThuNam @Nam",
                new SqlParameter("@Nam", namHienTai)
            ).FirstOrDefault();

            var lstDoanhThuNam = new List<DoanhThuNamViewModel>();
            if (doanhThuNam != null)
                lstDoanhThuNam.Add(doanhThuNam);

            // 2. Doanh thu theo quý
            var doanhThuQuy = data.Database.SqlQuery<DoanhThuQuyViewModel>(
                "EXEC ThongKeDoanhThu_Quy @Nam",
                new SqlParameter("@Nam", namHienTai)
            ).ToList();

            // 3. Doanh thu theo tháng
            var doanhThuThang = data.Database.SqlQuery<DoanhThuThangViewModel>(
                "EXEC ThongKeDoanhThuTheoThang @Nam",
                new SqlParameter("@Nam", namHienTai)
            ).ToList();

            // 4. Sản phẩm bán chạy — chỉ cộng số lượng của đơn hoàn thành/đã thanh toán MoMo.
            var sanPhamBanChay = data.Database.SqlQuery<SanPhamBanChayViewModel>(@"
                SELECT TOP 10
                    sp.TenSanPham,
                    ISNULL(SUM(ctdh.TongSoLuongBan), 0) AS TongSoLuongBan
                FROM SanPham sp
                LEFT JOIN ChiTietSanPham ctsp ON sp.MaSanPham = ctsp.MaSanPham
                LEFT JOIN (
                    SELECT ctdh.MaChiTietSanPham, SUM(ctdh.SoLuong) AS TongSoLuongBan
                    FROM ChiTietDonHang ctdh
                    INNER JOIN DonHang dh ON dh.MaDonHang = ctdh.MaDonHang
                    WHERE dh.TrangThai IN (N'Đã hoàn thành', N'Đã thanh toán bằng MoMo', N'Đã thanh toán MoMo', N'Đã thanh toán MoMo (mô phỏng)')
                    GROUP BY ctdh.MaChiTietSanPham
                ) ctdh ON ctdh.MaChiTietSanPham = ctsp.MaChiTiet
                GROUP BY sp.TenSanPham
                ORDER BY TongSoLuongBan DESC
            ").ToList();

            ViewBag.DanhSachNam = danhSachNam;

            var model = new AdminDashboardViewModel
            {
                TongDoanhThuNam = doanhThuNam?.TongDoanhThu ?? 0,
                SoLuongDonNam = doanhThuNam?.SoLuongDon ?? 0,
                Nam = namHienTai,
                DoanhThuNam = lstDoanhThuNam,
                DoanhThuQuy = doanhThuQuy,
                DoanhThuThang = doanhThuThang,
                SanPhamBanChay = sanPhamBanChay
            };

            return View(model);
        }

        private void NapDanhSachBienThe(int? maMau = null, int? maSize = null)
        {
            ViewBag.MaMau = new SelectList(data.MauSacs.OrderBy(m => m.TenMau), "MaMau", "TenMau", maMau);
            ViewBag.MaSize = new SelectList(data.Sizes.OrderBy(s => s.TenSize), "MaSize", "TenSize", maSize);
        }

        private string LuuAnhSanPham(HttpPostedFileBase upload)
        {
            string fileName = Path.GetFileName(upload.FileName);
            string directory = Server.MapPath("~/Content/Images");
            string path = Path.Combine(directory, fileName);
            if (System.IO.File.Exists(path))
            {
                string extension = Path.GetExtension(fileName);
                string baseName = Path.GetFileNameWithoutExtension(fileName);
                fileName = baseName + "_" + Guid.NewGuid().ToString("N").Substring(0, 8) + extension;
                path = Path.Combine(directory, fileName);
            }
            upload.SaveAs(path);
            return fileName;
        }

    }

}
