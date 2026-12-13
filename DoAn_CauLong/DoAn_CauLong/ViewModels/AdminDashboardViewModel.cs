using System;
using System.Collections.Generic;

namespace DoAn_CauLong.ViewModels
{
    public class AdminDashboardViewModel
    {
        public decimal TongDoanhThuNam { get; set; } = 0;
        public int SoLuongDonNam { get; set; } = 0;
        public int Nam { get; set; } = DateTime.Now.Year;

        public List<DoanhThuQuyViewModel> DoanhThuQuy { get; set; } = new List<DoanhThuQuyViewModel>();

        public List<DoanhThuNamViewModel> DoanhThuNam { get; set; } = new List<DoanhThuNamViewModel>();

        public List<DoanhThuThangViewModel> DoanhThuThang { get; set; } = new List<DoanhThuThangViewModel>();

        public List<SanPhamBanChayViewModel> SanPhamBanChay { get; set; } = new List<SanPhamBanChayViewModel>();
    }

    public class DoanhThuQuyViewModel
    {
        public int Quy { get; set; } = 0;
        public int Nam { get; set; }=0;
        public decimal TongDoanhThu { get; set; } = 0;
        public int SoLuongDon { get; set; } = 0;
    }

    public class DoanhThuNamViewModel
    {
        public int Nam { get; set; } = DateTime.Now.Year;
        public decimal TongDoanhThu { get; set; } = 0;
        public int SoLuongDon { get; set; } = 0;
    }

    public class DoanhThuThangViewModel
    {
        public int Thang { get; set; } = 1;
        public decimal TongDoanhThu { get; set; } = 0;
    }

    public class SanPhamBanChayViewModel
    {
        public string TenSanPham { get; set; } = string.Empty;
        public int TongSoLuongBan { get; set; } = 0;
    }
}
