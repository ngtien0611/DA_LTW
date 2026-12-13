using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace DoAn_CauLong.ViewModels
{
    public class CartItemViewModel
    {
        public int MaGioHang { get; set; } 
        public int MaChiTietSanPham { get; set; }
        public int SoLuong { get; set; }
        public int SoLuongTon { get; set; }

        public string TenSanPham { get; set; }
        public string HinhAnh { get; set; }
        public string TenMau { get; set; }
        public string TenSize { get; set; }
        public decimal GiaBan { get; set; } 

        public decimal ThanhTien
        {
            get { return GiaBan * SoLuong; }
        }
    }
}
