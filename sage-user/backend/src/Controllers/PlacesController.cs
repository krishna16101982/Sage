using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.Models.Interfaces;
using SageUserApi.AppFunctions.Interfaces;
using SageUserApi.AppValidations;
using SageUserApi.Globals;
using SageUserApi.Models;

namespace SageUserApi.Controllers
{
    /// <summary>
    /// The State and City drop-downs of Add company and the lead pages when the User Panel signs in from Sage's own database
    /// (with i2k2 sign-in they come from i2k2: api/user/company-api).
    /// </summary>
    [Route(ApplicationConstants.Api.RoutePrefix + "/places")]
    [ApiController]
    public class PlacesController : SalesControllerBase
    {
        private readonly IPlaceFunctions _placeFunctions;

        public PlacesController(ILoggerFunctions __loggerFunctions, IApiResponse __apiResponse, ISalesUserContextFunctions __userContext, IPlaceFunctions __placeFunctions)
            : base(__loggerFunctions, __apiResponse, __userContext)
        {
            _placeFunctions = __placeFunctions;
        }

        /// <summary>The active states and union territories, in list order.</summary>
        [HttpGet("states")]
        public async Task<IActionResult> GetStates(CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Places:GetStates";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                (List<PlaceOption> _result, IFunctionReturn _functionReturn) = await _placeFunctions.GetStatesAsync(_ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_result, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>The active cities of one state, by name.</summary>
        [HttpGet("states/{stateId:int}/cities")]
        public async Task<IActionResult> GetCities(int stateId, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Places:GetCities";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                (List<PlaceOption> _result, IFunctionReturn _functionReturn) = await _placeFunctions.GetCitiesAsync(stateId, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_result, _functionReturn);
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
