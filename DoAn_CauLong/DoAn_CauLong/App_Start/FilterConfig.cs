using System.Web;
using System.Linq;
using DoAn_CauLong.Models;
using System.Web.Mvc;

namespace DoAn_CauLong
{
    public sealed class AccountSessionFilter : IAuthorizationFilter
    {
        public void OnAuthorization(AuthorizationContext context)
        {
            var session = context.HttpContext.Session;
            if (session == null || session["MaTaiKhoan"] == null || context.IsChildAction) return;
            using (var db = new QLDN_CAULONGEntities())
            {
                var hash = db.Database.SqlQuery<string>(
                    "SELECT MatKhau FROM TaiKhoan WHERE MaTaiKhoan=@p0 AND MaQuyen=@p1 AND TrangThai=0",
                    session["MaTaiKhoan"], session["MaQuyen"] ?? -1).SingleOrDefault();
                if (hash == null || hash != session["PasswordVersion"] as string)
                    session.Clear();
            }
        }
    }

    public class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            filters.Add(new HandleErrorAttribute());
            filters.Add(new AccountSessionFilter(), -1);
        }
    }
}
