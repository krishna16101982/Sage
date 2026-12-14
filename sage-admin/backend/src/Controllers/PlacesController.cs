using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using SageAdminApi.AppFunctions;
using SageAdminApi.AppFunctions.Interfaces;
using SageAdminApi.AppValidations;
using SageAdminApi.Globals;
using SageAdminApi.Models;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.Models.Interfaces;
using SageCommonLib.Models.Paging;

namespace SageAdminApi.Controllers
{
    /// <summary>
    /// States / union territories and their cities: the User Panel's State and City drop-downs when it signs in from Sage's
    /// own database. Part of Settings: Setting.View to see, Setting.Edit to change.
    /// </summary>
    [Route(ApplicationConstants.Api.RoutePrefix + "/places")]
    [ApiController]
    public class PlacesController : AdminControllerBase
    {
        private readonly IPlaceFunctions _placeFunctions;

        public PlacesController(ILoggerFunctions __loggerFunctions, IPlaceFunctions __placeFunctions, IAuthorizationFunctions __authorizationFunctions, IApiResponse __apiResponse)
            : base(__loggerFunctions, __apiResponse, __authorizationFunctions)
        {
            _placeFunctions = __placeFunctions;
        }

        /// <summary>Every state and union territory (on and off), with its city counts and how many companies use it.</summary>
        [HttpGet("states")]
        [RequirePermission(PermissionConstants.SettingView)]
        public async Task<IActionResult> GetStates(CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Setting.View
            //*************************************************************
            string _methodName = "C:Places:GetStates";
            try
            {
                (List<StateDto> _result, IFunctionReturn _functionReturn) = await _placeFunctions.GetStatesAsync(_ct);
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

        /// <summary>Adds a state.</summary>
        [HttpPost("states")]
        [RequirePermission(PermissionConstants.SettingEdit)]
        public async Task<IActionResult> CreateState([FromBody] HttpStatePostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Setting.Edit
            //*************************************************************
            string _methodName = "C:Places:CreateState";
            try
            {
                (StateDto _result, IFunctionReturn _functionReturn) = await _placeFunctions.SaveStateAsync(null, _params, await ActorIdAsync(_ct), ClientIp, _ct);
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

        /// <summary>Renames, reorders or turns a state on / off.</summary>
        [HttpPut("states/{id:int}")]
        [RequirePermission(PermissionConstants.SettingEdit)]
        public async Task<IActionResult> UpdateState(int id, [FromBody] HttpStatePostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Setting.Edit
            //*************************************************************
            string _methodName = "C:Places:UpdateState";
            try
            {
                (StateDto _result, IFunctionReturn _functionReturn) = await _placeFunctions.SaveStateAsync(id, _params, await ActorIdAsync(_ct), ClientIp, _ct);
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

        /// <summary>One page of cities. Filters: stateId, search, status (Active / Inactive).</summary>
        [HttpGet("cities")]
        [RequirePermission(PermissionConstants.SettingView)]
        public async Task<IActionResult> GetCities([FromQuery] CityFilter _filter, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Setting.View
            //*************************************************************
            string _methodName = "C:Places:GetCities";
            try
            {
                (PagedResult<CityDto> _result, IFunctionReturn _functionReturn) = await _placeFunctions.GetCitiesAsync(_filter, _ct);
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

        /// <summary>Adds a city to a state.</summary>
        [HttpPost("cities")]
        [RequirePermission(PermissionConstants.SettingEdit)]
        public async Task<IActionResult> CreateCity([FromBody] HttpCityPostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Setting.Edit
            //*************************************************************
            string _methodName = "C:Places:CreateCity";
            try
            {
                (CityDto _result, IFunctionReturn _functionReturn) = await _placeFunctions.SaveCityAsync(null, _params, await ActorIdAsync(_ct), ClientIp, _ct);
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

        /// <summary>Renames a city, moves it to another state or turns it on / off.</summary>
        [HttpPut("cities/{id:int}")]
        [RequirePermission(PermissionConstants.SettingEdit)]
        public async Task<IActionResult> UpdateCity(int id, [FromBody] HttpCityPostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Setting.Edit
            //*************************************************************
            string _methodName = "C:Places:UpdateCity";
            try
            {
                (CityDto _result, IFunctionReturn _functionReturn) = await _placeFunctions.SaveCityAsync(id, _params, await ActorIdAsync(_ct), ClientIp, _ct);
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
