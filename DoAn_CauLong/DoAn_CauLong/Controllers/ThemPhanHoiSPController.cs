using DoAn_CauLong.Models;
using System;
using System.Data;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Mvc;

namespace DoAn_CauLong.Controllers
{
    public class ThemPhanHoiSPController : Controller
    {
        private readonly QLDN_CAULONGEntities data = new QLDN_CAULONGEntities();

        private int? GetMaKhachHangFromTaiKhoan(int maTaiKhoan)
        {
            var customer = data.KhachHangs.FirstOrDefault(kh => kh.MaTaiKhoan == maTaiKhoan);
            return customer?.MaKhachHang;
        }

        private bool DonHangDuDieuKien(int maDonHang, int maKhachHang, int maSanPham)
        {
            return data.DonHangs.Any(d => d.MaDonHang == maDonHang
                && d.MaKhachHang == maKhachHang
                && (d.TrangThai == "Đã hoàn thành"
                    || d.TrangThai == "Đã thanh toán bằng MoMo"
                    || d.TrangThai == "Đã thanh toán MoMo"
                    || d.TrangThai == "Đã thanh toán MoMo (mô phỏng)")
                && d.ChiTietDonHangs.Any(ct => ct.ChiTietSanPham.MaSanPham == maSanPham));
        }

        private bool DonHangDaDuocDanhGia(int maDonHang, int maKhachHang)
        {
            return data.Database.SqlQuery<int>(
                "SELECT COUNT(1) FROM PhanHoi WHERE MaDonHang = @MaDonHang AND MaKhachHang = @MaKhachHang",
                new SqlParameter("@MaDonHang", maDonHang),
                new SqlParameter("@MaKhachHang", maKhachHang)).Single() > 0;
        }

        [CheckLogin]
        public ActionResult ReviewForm(int maSP, int maDH)
        {
            if (Session["MaTaiKhoan"] == null) return RedirectToAction("DangNhap", "TaiKhoan");
            int maTaiKhoan = (int)Session["MaTaiKhoan"];
            int? maKhachHang = GetMaKhachHangFromTaiKhoan(maTaiKhoan);
            if (!maKhachHang.HasValue || !DonHangDuDieuKien(maDH, maKhachHang.Value, maSP))
            {
                TempData["Error"] = "Đơn hàng không hợp lệ để đánh giá sản phẩm này.";
                return RedirectToAction("Details", "DonHang", new { id = maDH });
            }

            if (DonHangDaDuocDanhGia(maDH, maKhachHang.Value))
            {
                TempData["Error"] = "Đơn hàng này đã được đánh giá rồi.";
                return RedirectToAction("Details", "DonHang", new { id = maDH });
            }

            ViewBag.MaSanPham = maSP;
            ViewBag.MaDonHang = maDH;
            return View();
        }

        [HttpPost, CheckLogin, ValidateAntiForgeryToken]
        public ActionResult SubmitReview(int maSP, int maDH, int danhGia, string noiDung)
        {
            if (Session["MaTaiKhoan"] == null) return RedirectToAction("DangNhap", "TaiKhoan");
            int? maKhachHang = GetMaKhachHangFromTaiKhoan((int)Session["MaTaiKhoan"]);
            if (!maKhachHang.HasValue || !DonHangDuDieuKien(maDH, maKhachHang.Value, maSP))
            {
                TempData["Error"] = "Đơn hàng không hợp lệ để đánh giá sản phẩm này.";
                return RedirectToAction("Details", "DonHang", new { id = maDH });
            }

            if (danhGia < 1 || danhGia > 5 || string.IsNullOrWhiteSpace(noiDung))
            {
                TempData["Error"] = "Vui lòng chọn số sao và nhập bình luận.";
                return RedirectToAction("ReviewForm", new { maSP, maDH });
            }

            if (DonHangDaDuocDanhGia(maDH, maKhachHang.Value))
            {
                TempData["Error"] = "Đơn hàng này đã được đánh giá rồi.";
                return RedirectToAction("Details", "DonHang", new { id = maDH });
            }

            try
            {
                data.Database.ExecuteSqlCommand(
                    "INSERT INTO PhanHoi (NoiDung, NgayPhanHoi, DanhGia, MaKhachHang, MaSanPham, MaDonHang) VALUES (@NoiDung, GETDATE(), @DanhGia, @MaKH, @MaSP, @MaDonHang)",
                    new SqlParameter("@NoiDung", SqlDbType.NVarChar, 255) { Value = noiDung.Trim() },
                    new SqlParameter("@DanhGia", danhGia),
                    new SqlParameter("@MaKH", maKhachHang.Value),
                    new SqlParameter("@MaSP", maSP),
                    new SqlParameter("@MaDonHang", maDH));
                TempData["Success"] = "Gửi đánh giá thành công.";
            }
            catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
            {
                TempData["Error"] = "Đơn hàng này đã được đánh giá rồi.";
            }
            catch (Exception)
            {
                TempData["Error"] = "Không thể gửi đánh giá lúc này. Vui lòng thử lại.";
            }

            return RedirectToAction("Details", "DonHang", new { id = maDH });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) data.Dispose();
            base.Dispose(disposing);
        }
    }
}
