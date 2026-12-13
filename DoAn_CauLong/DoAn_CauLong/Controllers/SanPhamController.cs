using DoAn_CauLong.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Web;
using System.Web.Mvc;
using System.Data.Entity;

namespace DoAn_CauLong.Controllers
{
    public class SanPhamController : Controller
    {

        QLDN_CAULONGEntities data = new QLDN_CAULONGEntities();

        private List<SelectListItem> TaoLuaChonLoc<T>(IEnumerable<T> duLieu, Func<T, int> layMa, Func<T, string> layTen, int[] daChon)
        {
            var danhSachDaChon = daChon ?? new int[0];
            return duLieu.Select(item => new SelectListItem
            {
                Value = layMa(item).ToString(),
                Text = layTen(item),
                Selected = danhSachDaChon.Contains(layMa(item))
            }).ToList();
        }

        private List<SelectListItem> TaoLuaChonLocChuoi(IEnumerable<string> duLieu, string[] daChon)
        {
            var danhSachDaChon = daChon ?? new string[0];
            return duLieu.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().OrderBy(x => x)
                .Select(x => new SelectListItem { Value = x, Text = x, Selected = danhSachDaChon.Contains(x) }).ToList();
        }

        private Dictionary<string, string> TaoBanDoLoai<T>(IEnumerable<T> quanHe, Func<T, int> layGiaTri, Func<T, int> layLoai)
        {
            return quanHe.GroupBy(layGiaTri).ToDictionary(
                group => group.Key.ToString(),
                group => string.Join(",", group.Select(layLoai).Distinct()));
        }

        private void NapDuLieuBoLoc(string tuKhoa, int[] maLoai, int[] maHang, int[] maNhaCungCap,
            int[] maMau, int[] maSize, string[] trongLuong, string[] doCanBang, string[] doCung,
            string[] chieuDai, string[] sucCang, string sapXepGia, bool khuyenMai, bool conHang)
        {
            var loaiOptions = TaoLuaChonLoc(data.LoaiSanPhams.OrderBy(x => x.TenLoai).ToList(), x => x.MaLoai, x => x.TenLoai, maLoai);
            var hangOptions = TaoLuaChonLoc(data.Hangs.OrderBy(x => x.TenHang).ToList(), x => x.MaHang, x => x.TenHang, maHang);
            var nhaCungCapOptions = TaoLuaChonLoc(data.NhaCungCaps.OrderBy(x => x.TenNhaCungCap).ToList(), x => x.MaNhaCungCap, x => x.TenNhaCungCap, maNhaCungCap);
            var mauOptions = TaoLuaChonLoc(data.MauSacs.OrderBy(x => x.TenMau).ToList(), x => x.MaMau, x => x.TenMau, maMau);
            var sizeOptions = TaoLuaChonLoc(data.Sizes.OrderBy(x => x.TenSize).ToList(), x => x.MaSize, x => x.TenSize, maSize);
            var thongSoVot = data.ThongSoVots.ToList();
            var trongLuongOptions = TaoLuaChonLocChuoi(thongSoVot.Select(x => x.TrongLuong), trongLuong);
            var doCanBangOptions = TaoLuaChonLocChuoi(thongSoVot.Select(x => x.DoCanBang), doCanBang);
            var doCungOptions = TaoLuaChonLocChuoi(thongSoVot.Select(x => x.DoCung), doCung);
            var chieuDaiOptions = TaoLuaChonLocChuoi(thongSoVot.Select(x => x.ChieuDai), chieuDai);
            var sucCangOptions = TaoLuaChonLocChuoi(thongSoVot.Select(x => x.SucCang), sucCang);

            var hangRelations = data.SanPhams.Where(x => !x.TrangThai && x.MaHang.HasValue && x.MaLoai.HasValue)
                .Select(x => new { GiaTri = x.MaHang.Value, MaLoai = x.MaLoai.Value }).ToList();
            var nhaCungCapRelations = data.SanPhams.Where(x => !x.TrangThai && x.MaNhaCungCap.HasValue && x.MaLoai.HasValue)
                .Select(x => new { GiaTri = x.MaNhaCungCap.Value, MaLoai = x.MaLoai.Value }).ToList();
            var mauRelations = data.ChiTietSanPhams.Where(x => x.SanPham != null && !x.SanPham.TrangThai && x.MaMau.HasValue && x.SanPham.MaLoai.HasValue)
                .Select(x => new { GiaTri = x.MaMau.Value, MaLoai = x.SanPham.MaLoai.Value }).ToList();
            var sizeRelations = data.ChiTietSanPhams.Where(x => x.SanPham != null && !x.SanPham.TrangThai && x.MaSize.HasValue && x.SanPham.MaLoai.HasValue)
                .Select(x => new { GiaTri = x.MaSize.Value, MaLoai = x.SanPham.MaLoai.Value }).ToList();

            ViewBag.FilterHangTypeMap = TaoBanDoLoai(hangRelations, x => x.GiaTri, x => x.MaLoai);
            ViewBag.FilterNhaCungCapTypeMap = TaoBanDoLoai(nhaCungCapRelations, x => x.GiaTri, x => x.MaLoai);
            ViewBag.FilterMauTypeMap = TaoBanDoLoai(mauRelations, x => x.GiaTri, x => x.MaLoai);
            ViewBag.FilterSizeTypeMap = TaoBanDoLoai(sizeRelations, x => x.GiaTri, x => x.MaLoai);
            ViewBag.FilterMaLoaiVot = data.LoaiSanPhams
                .Where(x => x.TenLoai.ToLower().Contains("vợt") || x.TenLoai.ToLower().Contains("vot"))
                .Select(x => (int?)x.MaLoai).FirstOrDefault();

            ViewBag.FilterLoaiOptions = loaiOptions;
            ViewBag.FilterHangOptions = hangOptions;
            ViewBag.FilterNhaCungCapOptions = nhaCungCapOptions;
            ViewBag.FilterMauOptions = mauOptions;
            ViewBag.FilterSizeOptions = sizeOptions;
            ViewBag.FilterTrongLuongOptions = trongLuongOptions;
            ViewBag.FilterDoCanBangOptions = doCanBangOptions;
            ViewBag.FilterDoCungOptions = doCungOptions;
            ViewBag.FilterChieuDaiOptions = chieuDaiOptions;
            ViewBag.FilterSucCangOptions = sucCangOptions;
            ViewBag.FilterKeyword = tuKhoa;
            ViewBag.FilterSapXepGia = sapXepGia ?? "popular";
            ViewBag.FilterKhuyenMai = khuyenMai;
            ViewBag.FilterConHang = conHang;

            var chips = new List<SelectListItem>();
            if (!string.IsNullOrWhiteSpace(tuKhoa))
                chips.Add(new SelectListItem { Text = "Từ khóa: " + tuKhoa.Trim(), Value = "keyword" });
            ThemChipLoc(chips, loaiOptions, "maLoai", "Loại");
            ThemChipLoc(chips, hangOptions, "maHang", "Hãng");
            ThemChipLoc(chips, nhaCungCapOptions, "maNhaCungCap", "Nhà cung cấp");
            ThemChipLoc(chips, mauOptions, "maMau", "Màu");
            ThemChipLoc(chips, sizeOptions, "maSize", "Size");
            ThemChipLoc(chips, trongLuongOptions, "trongLuong", "Trọng lượng");
            ThemChipLoc(chips, doCanBangOptions, "doCanBang", "Điểm cân bằng");
            ThemChipLoc(chips, doCungOptions, "doCung", "Độ cứng");
            ThemChipLoc(chips, chieuDaiOptions, "chieuDai", "Chiều dài");
            ThemChipLoc(chips, sucCangOptions, "sucCang", "Sức căng");
            if (khuyenMai) chips.Add(new SelectListItem { Text = "Đang khuyến mãi", Value = "khuyenMai" });
            if (conHang) chips.Add(new SelectListItem { Text = "Còn hàng", Value = "conHang" });
            ViewBag.ActiveFilterChips = chips;
        }

        private void ThemChipLoc(List<SelectListItem> chips, IEnumerable<SelectListItem> options, string tenTruong, string nhan)
        {
            foreach (var option in options.Where(x => x.Selected))
                chips.Add(new SelectListItem { Text = nhan + ": " + option.Text, Value = tenTruong + ":" + option.Value });
        }

        public ActionResult Index(string loai = null, string hang = null, string ten = null)
        {
            var query = data.SanPhams.Where(s => !s.TrangThai).AsQueryable();

            
            if (!string.IsNullOrEmpty(loai))
            {
               
                if (int.TryParse(loai, out int maLoai))
                {
                    query = query.Where(s => s.MaLoai == maLoai);
                }
                else
                {
                    
                    var key = loai.Trim().ToLower();
                    if (key == "vot" || key == "votc" || key == "vot-cau-long")
                    {
                        query = query.Where(s => s.LoaiSanPham.TenLoai.ToLower().Contains("vợt") || s.LoaiSanPham.TenLoai.ToLower().Contains("vot"));
                    }
                    else if (key == "giay" || key.Contains("giày"))
                    {
                        query = query.Where(s => s.LoaiSanPham.TenLoai.ToLower().Contains("giày") || s.LoaiSanPham.TenLoai.ToLower().Contains("giay"));
                    }
                    else if (key == "aoquan" || key.Contains("ao") || key.Contains("áo"))
                    {
                        query = query.Where(s => s.LoaiSanPham.TenLoai.ToLower().Contains("áo") || s.LoaiSanPham.TenLoai.ToLower().Contains("ao"));
                    }
                    else if (key == "phukien" || key.Contains("phu"))
                    {
                        query = query.Where(s => s.LoaiSanPham.TenLoai.ToLower().Contains("phụ") || s.LoaiSanPham.TenLoai.ToLower().Contains("phu"));
                    }
                    else
                    {
                        
                        query = query.Where(s => s.LoaiSanPham.TenLoai.ToLower().Contains(key));
                    }
                }
            }

            
            if (!string.IsNullOrEmpty(hang))
            {
                var hangKey = hang.Trim();
               
                var hangEntity = data.Hangs.FirstOrDefault(h => h.TenHang.Equals(hangKey, StringComparison.OrdinalIgnoreCase));
                if (hangEntity != null)
                {
                    query = query.Where(s => s.MaHang == hangEntity.MaHang);
                }
                else
                {
                    
                    query = query.Where(s => s.Hang.TenHang.ToLower().Contains(hangKey.ToLower()));
                }
            }

            
            if (!string.IsNullOrEmpty(ten))
            {
                var tenKey = ten.Trim().ToLower();
                query = query.Where(s => s.TenSanPham.ToLower().Contains(tenKey));
            }

            
            var result = query
                .Include(s => s.LoaiSanPham)
                .Include(s => s.Hang)
                .Include(s => s.KhuyenMai)
                .OrderByDescending(s => s.NgayTao)
                .ToList();

            NapDuLieuBoLoc(ten, null, null, null, null, null, null, null, null, null, null, "new", false, false);
            return View(result);
        }

        // Action: tìm kiếm sản phẩm (Form tìm kiếm trên _Layout.cshtml gửi tới đây)
        [HttpGet]
        public ActionResult TimKiem(string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
            {
                // nếu không có từ khóa, chuyển về trang danh sách chung
                return RedirectToAction("Index");
            }

            var key = keyword.Trim().ToLower();

            // Tìm sản phẩm có tên chứa từ khóa, hoặc hãng chứa từ khóa, hoặc loại chứa từ khóa
            var results = data.SanPhams
                .Where(s => !s.TrangThai && (s.TenSanPham.ToLower().Contains(key)
                            || s.Hang.TenHang.ToLower().Contains(key)
                            || s.LoaiSanPham.TenLoai.ToLower().Contains(key)))
                .OrderByDescending(s => s.NgayTao)
                .Include(s => s.KhuyenMai)
                .ToList();

            ViewBag.Title = $"Kết quả tìm kiếm cho '{keyword}'";
            ViewBag.Keyword = keyword;
            NapDuLieuBoLoc(keyword, null, null, null, null, null, null, null, null, null, null, "new", false, false);
            return View("Index", results);
        }

        [HttpGet]
        public ActionResult TimKiemNangCao(string keyword, int[] maLoai, int[] maHang, int[] maNhaCungCap,
            int[] maMau, int[] maSize, string[] trongLuong, string[] doCanBang, string[] doCung,
            string[] chieuDai, string[] sucCang, string sapXepGia, bool khuyenMai = false, bool conHang = false)
        {
            if (string.IsNullOrWhiteSpace(sapXepGia)) sapXepGia = "new";
            var query = data.SanPhams.Where(sp => !sp.TrangThai).AsQueryable();
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var tuKhoa = keyword.Trim().ToLower();
                query = query.Where(sp => sp.TenSanPham.ToLower().Contains(tuKhoa));
            }

            maLoai = (maLoai ?? new int[0]).Distinct().ToArray();
            maHang = (maHang ?? new int[0]).Distinct().ToArray();
            maNhaCungCap = (maNhaCungCap ?? new int[0]).Distinct().ToArray();
            maMau = (maMau ?? new int[0]).Distinct().ToArray();
            maSize = (maSize ?? new int[0]).Distinct().ToArray();
            trongLuong = (trongLuong ?? new string[0]).Distinct().ToArray();
            doCanBang = (doCanBang ?? new string[0]).Distinct().ToArray();
            doCung = (doCung ?? new string[0]).Distinct().ToArray();
            chieuDai = (chieuDai ?? new string[0]).Distinct().ToArray();
            sucCang = (sucCang ?? new string[0]).Distinct().ToArray();

            if (maLoai.Length > 0) query = query.Where(sp => sp.MaLoai.HasValue && maLoai.Contains(sp.MaLoai.Value));
            if (maHang.Length > 0) query = query.Where(sp => sp.MaHang.HasValue && maHang.Contains(sp.MaHang.Value));
            if (maNhaCungCap.Length > 0) query = query.Where(sp => sp.MaNhaCungCap.HasValue && maNhaCungCap.Contains(sp.MaNhaCungCap.Value));
            if (maMau.Length > 0) query = query.Where(sp => sp.ChiTietSanPhams.Any(ct => ct.MaMau.HasValue && maMau.Contains(ct.MaMau.Value)));
            if (maSize.Length > 0) query = query.Where(sp => sp.ChiTietSanPhams.Any(ct => ct.MaSize.HasValue && maSize.Contains(ct.MaSize.Value)));
            if (trongLuong.Length > 0) query = query.Where(sp => sp.ChiTietSanPhams.Any(ct => ct.ThongSoVots.Any(ts => ts.TrongLuong != null && trongLuong.Contains(ts.TrongLuong))));
            if (doCanBang.Length > 0) query = query.Where(sp => sp.ChiTietSanPhams.Any(ct => ct.ThongSoVots.Any(ts => ts.DoCanBang != null && doCanBang.Contains(ts.DoCanBang))));
            if (doCung.Length > 0) query = query.Where(sp => sp.ChiTietSanPhams.Any(ct => ct.ThongSoVots.Any(ts => ts.DoCung != null && doCung.Contains(ts.DoCung))));
            if (chieuDai.Length > 0) query = query.Where(sp => sp.ChiTietSanPhams.Any(ct => ct.ThongSoVots.Any(ts => ts.ChieuDai != null && chieuDai.Contains(ts.ChieuDai))));
            if (sucCang.Length > 0) query = query.Where(sp => sp.ChiTietSanPhams.Any(ct => ct.ThongSoVots.Any(ts => ts.SucCang != null && sucCang.Contains(ts.SucCang))));

            if (conHang)
                query = query.Where(sp => sp.ChiTietSanPhams.Any(ct => ct.SoLuongTon > 0));

            if (khuyenMai)
            {
                var homNay = DateTime.Today;
                query = query.Where(sp => sp.KhuyenMai != null
                    && (!sp.KhuyenMai.NgayBatDau.HasValue || DbFunctions.TruncateTime(sp.KhuyenMai.NgayBatDau) <= homNay)
                    && (!sp.KhuyenMai.NgayKetThuc.HasValue || DbFunctions.TruncateTime(sp.KhuyenMai.NgayKetThuc) >= homNay));
            }

            if (sapXepGia == "asc")
                query = query.OrderBy(sp => sp.GiaGoc);
            else if (sapXepGia == "desc")
                query = query.OrderByDescending(sp => sp.GiaGoc);
            else if (sapXepGia == "hot")
                query = query.OrderByDescending(sp => sp.KhuyenMai.PhanTramGiam).ThenByDescending(sp => sp.NgayTao);
            else if (sapXepGia == "new")
                query = query.OrderByDescending(sp => sp.NgayTao);
            else
                query = query.OrderByDescending(sp => sp.PhanHois.Count()).ThenByDescending(sp => sp.NgayTao);

            var ketQua = query
                .Include(sp => sp.Hang)
                .Include(sp => sp.LoaiSanPham)
                .Include(sp => sp.KhuyenMai)
                .ToList();

            ViewBag.Title = "Danh sách sản phẩm";
            NapDuLieuBoLoc(keyword, maLoai, maHang, maNhaCungCap, maMau, maSize, trongLuong, doCanBang,
                doCung, chieuDai, sucCang, sapXepGia, khuyenMai, conHang);
            return View("Index", ketQua);
        }

        // GET: KhuyenMai Index - danh sách sản phẩm khuyến mãi
        public ActionResult KhuyenMai()
        {
            var today = DateTime.Now.Date;

            // Lấy các chương trình khuyến mãi đang có hiệu lực
            var activePromotions = data.KhuyenMais
                .Where(k => (!k.NgayBatDau.HasValue || k.NgayBatDau.Value <= today)
                         && (!k.NgayKetThuc.HasValue || k.NgayKetThuc.Value >= today))
                .ToList();

            if (!activePromotions.Any())
            {
                return View("~/Views/KhuyenMai/Index.cshtml", new List<SanPham>());
            }

            // Lấy tất cả sản phẩm có MaKhuyenMai trùng với activePromotions
            var promoIds = activePromotions.Select(k => k.MaKhuyenMai).ToList();

            var products = data.SanPhams
                .Include(s => s.KhuyenMai)
                .Where(s => !s.TrangThai && s.MaKhuyenMai.HasValue && promoIds.Contains(s.MaKhuyenMai.Value))
                .ToList();

            return View("~/Views/KhuyenMai/Index.cshtml", products);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                data.Dispose();
            }
            base.Dispose(disposing);
        }
        // GET: SanPham
        public ActionResult ViewAllProduct(int maLoai)
        {
            // 1. Lấy tên loại sản phẩm để hiển thị trên tiêu đề trang
            var loaiSanPham = data.LoaiSanPhams
                .SingleOrDefault(l => l.MaLoai == maLoai);

            if (loaiSanPham == null)
            {
                return HttpNotFound();
            }

            // 2. Lấy tất cả sản phẩm thuộc loại này
            var sanPhams = data.SanPhams
                .Where(sp => !sp.TrangThai && sp.MaLoai == maLoai)
                .Include(sp => sp.LoaiSanPham) // Tùy chọn: Bao gồm thông tin loại nếu cần
                .Include(sp => sp.KhuyenMai)
                .ToList();

            // 3. Truyền danh sách sản phẩm và tên loại vào View
            ViewBag.TenLoai = loaiSanPham.TenLoai;
            return View(sanPhams);

        }
    }
}
