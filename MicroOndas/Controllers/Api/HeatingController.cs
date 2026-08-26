using System.Web.Http;
using MicroOndas.Api;
using MicroOndas.Infrastructure;
using MicroOndas.Models;

namespace MicroOndas.Controllers.Api
{
    [BearerAuthorize]
    [RoutePrefix("api/heating")]
    public sealed class HeatingController : ApiController
    {
        [HttpGet, Route("status")]
        public IHttpActionResult Status()
        {
            return Ok(ApiResponse<MicrowaveSnapshot>.Ok(AppServices.Microwave.GetStatus()));
        }

        [HttpPost, Route("start")]
        public IHttpActionResult Start(HeatingRequest request)
        {
            return Ok(ApiResponse<MicrowaveSnapshot>.Ok(AppServices.Microwave.Start(request)));
        }

        [HttpPost, Route("add-30-seconds")]
        public IHttpActionResult AddThirtySeconds()
        {
            return Ok(ApiResponse<MicrowaveSnapshot>.Ok(AppServices.Microwave.AddThirtySeconds()));
        }

        [HttpPost, Route("pause-cancel")]
        public IHttpActionResult PauseOrCancel()
        {
            return Ok(ApiResponse<MicrowaveSnapshot>.Ok(AppServices.Microwave.PauseOrCancel()));
        }

        [HttpPost, Route("cancel")]
        public IHttpActionResult Cancel()
        {
            return Ok(ApiResponse<MicrowaveSnapshot>.Ok(AppServices.Microwave.Cancel()));
        }
    }
}
