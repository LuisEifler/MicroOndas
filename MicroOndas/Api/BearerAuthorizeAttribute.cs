using System.Net;
using System.Net.Http;
using System.Web.Http.Controllers;
using System.Web.Http.Filters;
using MicroOndas.Infrastructure;

namespace MicroOndas.Api
{
    public sealed class BearerAuthorizeAttribute : AuthorizationFilterAttribute
    {
        public override void OnAuthorization(HttpActionContext actionContext)
        {
            var authorization = actionContext.Request.Headers.Authorization;
            string username;
            if (authorization == null || authorization.Scheme != "Bearer" ||
                !AppServices.Authentication.TryValidateToken(authorization.Parameter, out username))
            {
                actionContext.Response = actionContext.Request.CreateResponse(
                    HttpStatusCode.Unauthorized,
                    ApiResponse<object>.Fail("unauthorized", "Autenticação Bearer Token obrigatória."));
                return;
            }

            actionContext.Request.Properties["AuthenticatedUsername"] = username;
        }
    }
}
