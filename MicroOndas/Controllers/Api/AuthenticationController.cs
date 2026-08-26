using System.Net;
using System.Net.Http;
using System.Web.Http;
using MicroOndas.Api;
using MicroOndas.Infrastructure;
using MicroOndas.Models;

namespace MicroOndas.Controllers.Api
{
    [RoutePrefix("api/auth")]
    public sealed class AuthenticationController : ApiController
    {
        [HttpGet, Route("setup-status")]
        public IHttpActionResult SetupStatus()
        {
            return Ok(ApiResponse<object>.Ok(new
            {
                configured = AppServices.Authentication.HasCredentials()
            }));
        }

        [HttpPost, Route("configure")]
        public IHttpActionResult Configure(ConfigureCredentialsRequest request)
        {
            if (AppServices.Authentication.HasCredentials() && !HasValidBearer())
            {
                return ResponseMessage(Request.CreateResponse(
                    HttpStatusCode.Unauthorized,
                    ApiResponse<object>.Fail(
                        "unauthorized",
                        "Autentique-se antes de alterar as credenciais.")));
            }

            request = request ?? new ConfigureCredentialsRequest();
            AppServices.Authentication.Configure(request.Username, request.Password);
            return Ok(ApiResponse<object>.Ok(new { configured = true }));
        }

        [HttpPost, Route("token")]
        public IHttpActionResult Token(LoginRequest request)
        {
            request = request ?? new LoginRequest();
            return Ok(ApiResponse<AuthenticationResult>.Ok(
                AppServices.Authentication.Authenticate(request.Username, request.Password)));
        }

        [HttpGet, BearerAuthorize, Route("status")]
        public IHttpActionResult Status()
        {
            return Ok(ApiResponse<object>.Ok(new
            {
                authenticated = true,
                username = Request.Properties["AuthenticatedUsername"]
            }));
        }

        private bool HasValidBearer()
        {
            var authorization = Request.Headers.Authorization;
            string username;
            return authorization != null && authorization.Scheme == "Bearer" &&
                AppServices.Authentication.TryValidateToken(authorization.Parameter, out username);
        }
    }
}
