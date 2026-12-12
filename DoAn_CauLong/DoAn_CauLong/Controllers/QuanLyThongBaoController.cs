using DoAn_CauLong.Models;
using DoAn_CauLong.ViewModels;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using DoAn_CauLong.Filters;

namespace DoAn_CauLong.Controllers
{
    [CheckAdmin]
    public class QuanLyThongBaoController : Controller
    {
        // GET: QuanLyThongBao
        public ActionResult ThongBao()
        {
            using (var db = new QLDN_CAULONGEntities())
            {
                var data = db.Database.SqlQuery<ThongBaoViewModel>(
                    "EXEC SP_ThongBaoDanhGiaThap"
                ).ToList();

                return View(data);
            }
        }
        public ActionResult SoThongBao()
        {
            using (var data = new QLDN_CAULONGEntities())
            {
                int soThongBao = data.Database.SqlQuery<int>(
                    @"SELECT COUNT(1)
                      FROM PhanHoi PH
                      INNER JOIN KhachHang KH ON PH.MaKhachHang = KH.MaKhachHang
                      INNER JOIN SanPham SP ON PH.MaSanPham = SP.MaSanPham
                      WHERE PH.DanhGia <= 2").Single();

                return Content(soThongBao.ToString());
            }
        }

    }
}
