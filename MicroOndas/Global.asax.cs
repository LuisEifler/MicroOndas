using System.Web.Http;
using System.Web.Mvc;
using System.Web.Routing;

namespace MicroOndas
{
    public class MvcApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
            AreaRegistration.RegisterAllAreas();
            GlobalConfiguration.Configure(WebApiConfig.Register);
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
        }

        protected void Application_Error()
        {
            var exception = Server.GetLastError();
            if (exception != null)
            {
                Infrastructure.AppServices.Logger.Log(
                    exception,
                    Request == null ? "Erro global" : Request.HttpMethod + " " + Request.RawUrl);
            }
        }
    }
}
