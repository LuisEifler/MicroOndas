using System.Net;
using System.Net.Http;
using System.Web.Http.Filters;
using MicroOndas.Infrastructure;
using MicroOndas.Models;

namespace MicroOndas.Api
{
    public sealed class ApiExceptionFilterAttribute : ExceptionFilterAttribute
    {
        public override void OnException(HttpActionExecutedContext context)
        {
            var businessException = context.Exception as BusinessRuleException;
            if (businessException != null)
            {
                context.Response = context.Request.CreateResponse(
                    HttpStatusCode.BadRequest,
                    ApiResponse<object>.Fail(businessException.Code, businessException.Message));
                return;
            }

            AppServices.Logger.Log(context.Exception, context.Request.Method + " " + context.Request.RequestUri);
            context.Response = context.Request.CreateResponse(
                HttpStatusCode.InternalServerError,
                ApiResponse<object>.Fail("internal_error", "Ocorreu um erro inesperado. Consulte o log da aplicação."));
        }
    }
}
