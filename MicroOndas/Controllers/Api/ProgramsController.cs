using System.Web.Http;
using MicroOndas.Api;
using MicroOndas.Infrastructure;
using MicroOndas.Models;

namespace MicroOndas.Controllers.Api
{
    [BearerAuthorize]
    [RoutePrefix("api/programs")]
    public sealed class ProgramsController : ApiController
    {
        [HttpGet, Route("")]
        public IHttpActionResult GetAll() => Ok(ApiResponse<object>.Ok(AppServices.Programs.GetAll()));

        [HttpGet, Route("{id}")]
        public IHttpActionResult Get(string id) => Ok(ApiResponse<HeatingProgram>.Ok(AppServices.Programs.GetById(id)));

        [HttpPost, Route("")]
        public IHttpActionResult Create(HeatingProgram program) => Ok(ApiResponse<HeatingProgram>.Ok(AppServices.Programs.Create(program)));

        [HttpPut, Route("{id}")]
        public IHttpActionResult Update(string id, HeatingProgram program) => Ok(ApiResponse<HeatingProgram>.Ok(AppServices.Programs.Update(id, program)));
        

        [HttpDelete, Route("{id}")]
        public IHttpActionResult Delete(string id)
        {
            AppServices.Programs.Delete(id);
            return Ok(ApiResponse<object>.Ok(new { deleted = true }));
        }
    }
}
