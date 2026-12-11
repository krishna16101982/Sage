using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.Models.Interfaces;
using SageUserApi.AppFunctions;
using SageUserApi.AppFunctions.Interfaces;
using SageUserApi.Globals;

namespace SageUserApi.Controllers
{
    /// <summary>
    /// The i2k2 lists for the Add company page (sign-in through i2k2, AuthSettings:LoginSource = CompanyApi), read with the
    /// signed-in person's own i2k2 login. The i2k2 tokens never leave the server.
    /// </summary>
    [Route(ApplicationConstants.Api.RoutePrefix + "/company-api")]
    [ApiController]
    public class CompanyApiController : SalesControllerBase
    {
        private readonly ICompanyApiLookups _lookups;

        public CompanyApiController(ILoggerFunctions __loggerFunctions, IApiResponse __apiResponse, ISalesUserContextFunctions __userContext, ICompanyApiLookups __lookups)
            : base(__loggerFunctions, __apiResponse, __userContext)
        {
            _lookups = __lookups;
        }

        /// <summary>States, industries, business types and types of customer.</summary>
        [HttpGet("lists")]
        public Task<IActionResult> GetLists(CancellationToken _ct) => WithUserAsync("C:CompanyApi:GetLists", async _user =>
        {
            var (_lists, _fr) = await _lookups.GetListsAsync(_user, _ct);
            return Result(_lists, _fr);
        }, _ct);

        /// <summary>The cities of one state (stateId = the i2k2 state_id).</summary>
        [HttpGet("cities")]
        public Task<IActionResult> GetCities([FromQuery] string stateId, CancellationToken _ct) => WithUserAsync("C:CompanyApi:GetCities", async _user =>
        {
            var (_cities, _fr) = await _lookups.GetCitiesAsync(_user, stateId, _ct);
            return Result(_cities, _fr);
        }, _ct);
    }
}
