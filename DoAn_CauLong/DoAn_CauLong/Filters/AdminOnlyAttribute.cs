using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace DoAn_CauLong.Filters
{
    public class AdminOnlyAttribute : AuthorizeAttribute
    {
        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            var role = httpContext.Session?["MaQuyen"];
            return role is int && (int)role == 1;
        }

        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            if (filterContext.HttpContext.Session?["MaTaiKhoan"] == null)
            {
                filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary(
                    new { controller = "TaiKhoan", action = "DangNhap" }));
                return;
            }

            filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary(
                new { controller = "Home", action = "Index" }));
        }
    }
}
