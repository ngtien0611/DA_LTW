using DoAn_CauLong.Models;
using DoAn_CauLong.Filters; // << Thêm 'using' này
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using System;

namespace DoAn_CauLong.Controllers
{
    [CheckAdmin] 
    public class QuanLyDonHangController : Controller
    {
        QLDN_CAULONGEntities data = new QLDN_CAULONGEntities();

        // GET: /QuanLyDonHang/Index
        
        public ActionResult Index(string trangThai, DateTime? tuNgay, DateTime? denNgay, int? ngay, int? thang, int? nam)
        {
            var query = data.DonHangs.Include(d => d.KhachHang).AsQueryable();

            if (!string.IsNullOrWhiteSpace(trangThai))
                query = query.Where(d => d.TrangThai == trangThai);

            bool khoangNgayHopLe = !tuNgay.HasValue || !denNgay.HasValue || tuNgay.Value.Date <= denNgay.Value.Date;
            if (!khoangNgayHopLe)
                ViewBag.FilterError = "Ngày bắt đầu không thể sau ngày kết thúc.";
            else
            {
                if (tuNgay.HasValue)
                {
                    var start = tuNgay.Value.Date;
                    query = query.Where(d => d.NgayDat >= start);
                }
                if (denNgay.HasValue)
                {
                    var endExclusive = denNgay.Value.Date.AddDays(1);
                    query = query.Where(d => d.NgayDat < endExclusive);
                }
            }

            if (ngay >= 1 && ngay <= 31)
                query = query.Where(d => d.NgayDat.HasValue && d.NgayDat.Value.Day == ngay.Value);
            if (thang >= 1 && thang <= 12)
                query = query.Where(d => d.NgayDat.HasValue && d.NgayDat.Value.Month == thang.Value);
            if (nam >= 1900 && nam <= 2100)
                query = query.Where(d => d.NgayDat.HasValue && d.NgayDat.Value.Year == nam.Value);

            ViewBag.TrangThaiList = new SelectList(
                data.DonHangs.Select(d => d.TrangThai).Distinct().OrderBy(s => s).ToList(),
                trangThai);
            ViewBag.NgayList = new SelectList(
                Enumerable.Range(1, 31).Select(x => new { Value = x, Text = x.ToString("00") }),
                "Value", "Text", ngay);
            ViewBag.ThangList = new SelectList(
                Enumerable.Range(1, 12).Select(x => new { Value = x, Text = "Tháng " + x }),
                "Value", "Text", thang);
            ViewBag.TrangThai = trangThai;
            ViewBag.TuNgay = tuNgay.HasValue ? tuNgay.Value.ToString("yyyy-MM-dd") : string.Empty;
            ViewBag.DenNgay = denNgay.HasValue ? denNgay.Value.ToString("yyyy-MM-dd") : string.Empty;
            ViewBag.Nam = nam;

            var orders = query.OrderByDescending(d => d.NgayDat).ToList();
            return View(orders);
        }

       
        public ActionResult Details(int id) 
        {
            var donHang = data.DonHangs
                .Include(d => d.KhachHang)
                .Include(d => d.ChiTietDonHangs.Select(ct => ct.ChiTietSanPham.SanPham))
                .Include(d => d.ChiTietDonHangs.Select(ct => ct.ChiTietSanPham.MauSac))
                .Include(d => d.ChiTietDonHangs.Select(ct => ct.ChiTietSanPham.Size))
                .FirstOrDefault(d => d.MaDonHang == id);

            if (donHang == null)
            {
                TempData["Error"] = "Không tìm thấy đơn hàng.";
                return RedirectToAction("Index");
            }

            return View(donHang);
        }


        
        // Action để cập nhật trạng thái đơn hàng
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SetTrangThai(int id, string trangThaiMoi)
        {
            // Lấy đơn hàng VÀ các chi tiết của nó
            var donHang = data.DonHangs.Include(d => d.ChiTietDonHangs).FirstOrDefault(d => d.MaDonHang == id);
            if (donHang == null)
            {
                TempData["Error"] = "Không tìm thấy đơn hàng.";
                return RedirectToAction("Index");
            }

            string trangThaiCu = donHang.TrangThai;
            bool laDonMoMoThat = (donHang.GhiChu ?? "").Contains("(Thanh toán qua MoMo)");
            bool laMoMo = laDonMoMoThat || (donHang.GhiChu ?? "").Contains("(Thanh toán MoMo mô phỏng)");
            if (laMoMo && !(
                (trangThaiCu == "Chờ xác nhận" && trangThaiMoi == "Đang xử lý") ||
                (trangThaiCu == "Đang xử lý" && trangThaiMoi == "Đang giao hàng") ||
                (trangThaiCu == "Đang giao hàng" && trangThaiMoi == "Đã hoàn thành") ||
                (trangThaiMoi == "Đã hủy" && new[] { "Chờ thanh toán MoMo", "Chờ xác nhận",
                    "Yêu cầu hủy", "Đang xử lý", "Đang giao hàng" }.Contains(trangThaiCu))))
            {
                TempData["Error"] = "Trạng thái đơn MoMo không phù hợp. Hãy kiểm tra lại đơn hàng.";
                return RedirectToAction("Details", new { id });
            }

            if (trangThaiCu == "Chờ xác nhận" && trangThaiMoi == "Đang xử lý")
            {
                using (var transaction = data.Database.BeginTransaction())
                {
                    try
                    {
                        DoiTrangThai(id, trangThaiCu, trangThaiMoi);
                        if (laDonMoMoThat)
                        {
                            // MoMo qua cổng chưa giữ kho khi thanh toán.
                            foreach (var item in donHang.ChiTietDonHangs)
                            {
                                var soLuong = item.SoLuong ?? 0;
                                if (soLuong <= 0 || data.Database.ExecuteSqlCommand(
                                    "UPDATE dbo.ChiTietSanPham SET SoLuongTon=SoLuongTon-@p0 WHERE MaChiTiet=@p1 AND SoLuongTon>=@p0",
                                    soLuong, item.MaChiTietSanPham) != 1)
                                    throw new InvalidOperationException("Không đủ tồn kho. Vui lòng kiểm tra đơn đã thanh toán.");
                            }
                        }
                        transaction.Commit();
                        TempData["Success"] = "Đã xác nhận đơn hàng.";
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        TempData["Error"] = "Lỗi khi xác nhận đơn hàng: " + ex.Message;
                    }
                }
            }
           
            // CASE 2: ADMIN HỦY ĐƠN (Hủy đơn đã được xử lý)
          
            else if ((trangThaiCu == "Chờ xác nhận" || trangThaiCu == "Yêu cầu hủy"
                || trangThaiCu == "Đang xử lý" || trangThaiCu == "Đang giao hàng")
                && trangThaiMoi == "Đã hủy")
            {
                using (var transaction = data.Database.BeginTransaction())
                {
                    try
                    {
                        DoiTrangThai(id, trangThaiCu, trangThaiMoi);
                        // MoMo mô phỏng đã trừ kho khi khách xác nhận thanh toán.
                        bool daTruKho = !laDonMoMoThat || trangThaiCu == "Đang xử lý" || trangThaiCu == "Đang giao hàng";
                        if (daTruKho)
                        {
                            foreach (var item in donHang.ChiTietDonHangs)
                            {
                                data.Database.ExecuteSqlCommand(
                                    "UPDATE dbo.ChiTietSanPham SET SoLuongTon=ISNULL(SoLuongTon,0)+@p0 WHERE MaChiTiet=@p1",
                                    item.SoLuong ?? 0, item.MaChiTietSanPham);
                            }
                        }
                        transaction.Commit();
                        TempData["Success"] = daTruKho ? "Đã hủy đơn hàng và hoàn trả tồn kho." : "Đã hủy đơn hàng.";
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        TempData["Error"] = "Lỗi khi hủy đơn hàng: " + ex.Message;
                    }
                }
            }
            
            // CASE 3: CÁC THAY ĐỔI KHÁC (Không ảnh hưởng tồn kho)
            // (VD: Đang xử lý -> Đang giao hàng, Chờ xác nhận -> Đã hủy)
           
            else
            {
                try
                {
                    DoiTrangThai(id, trangThaiCu, trangThaiMoi);
                    TempData["Success"] = "Cập nhật trạng thái thành công!";
                }
                catch (Exception ex)
                {
                    TempData["Error"] = "Lỗi: " + ex.Message;
                }
            }

            // Quay lại trang chi tiết vừa cập nhật
            return RedirectToAction("Details", new { id = id });
        }

        private void DoiTrangThai(int id, string trangThaiCu, string trangThaiMoi)
        {
            if (data.Database.ExecuteSqlCommand(
                "UPDATE dbo.DonHang SET TrangThai=@p0 WHERE MaDonHang=@p1 AND TrangThai=@p2",
                trangThaiMoi, id, trangThaiCu) != 1)
                throw new InvalidOperationException("Đơn hàng đã thay đổi. Hãy tải lại trang.");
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
