using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.Models.Interfaces;
using SageUserApi.AppFunctions;
using SageUserApi.AppFunctions.Interfaces;
using SageUserApi.Globals;
using System;
using SageUserApi.AppValidations;
using SageUserApi.Models;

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
        public async Task<IActionResult> GetLists(CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:CompanyApi:GetLists";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_lists, _functionReturn) = await _lookups.GetListsAsync(_user, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_lists, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>The cities of one state (stateId = the i2k2 state_id).</summary>
        [HttpGet("cities")]
        public async Task<IActionResult> GetCities([FromQuery] string stateId, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:CompanyApi:GetCities";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_cities, _functionReturn) = await _lookups.GetCitiesAsync(_user, stateId, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_cities, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }
    }
}
