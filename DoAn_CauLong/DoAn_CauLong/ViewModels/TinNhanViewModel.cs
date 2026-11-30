using System;
namespace DoAn_CauLong.ViewModels
{
    public class TinNhanViewModel
    {
        public long MaTinNhan { get; set; }
        public int MaTaiKhoanGui { get; set; }
        public bool LaNhanVien { get; set; }
        public string NoiDung { get; set; }
        public DateTime NgayGui { get; set; }
    }
}
