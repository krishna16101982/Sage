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
using SageAdminApi.Models.HttpPost;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.Models.Interfaces;

namespace SageAdminApi.Controllers
{
    /// <summary>Application settings (dbo.Settings): list and change values.</summary>
    [Route(ApplicationConstants.Api.RoutePrefix + "/settings")]
    [ApiController]
    public class SettingsController : AdminControllerBase
    {
        private readonly ISettingFunctions _settingFunctions;

        public SettingsController(ILoggerFunctions __loggerFunctions, ISettingFunctions __settingFunctions, IAuthorizationFunctions __authorizationFunctions, IApiResponse __apiResponse)
            : base(__loggerFunctions, __apiResponse, __authorizationFunctions)
        {
            _settingFunctions = __settingFunctions;
        }

        [HttpGet]
        [RequirePermission(PermissionConstants.SettingView)]
        public async Task<IActionResult> GetSettings(CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Setting.View
            //*************************************************************
            string _methodName = "C:Settings:GetSettings";
            try
            {
                (List<SettingDto> _result, IFunctionReturn _functionReturn) = await _settingFunctions.GetSettingsAsync(_ct);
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

        /// <summary>Change one value; it is checked against the setting's type and limits.</summary>
        [HttpPut("{key}")]
        [RequirePermission(PermissionConstants.SettingEdit)]
        public async Task<IActionResult> UpdateSetting(string key, [FromBody] HttpSettingPutParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Setting.Edit
            //*************************************************************
            string _methodName = "C:Settings:UpdateSetting";
            try
            {
                (SettingDto _result, IFunctionReturn _functionReturn) = await _settingFunctions.UpdateSettingAsync(key, _params, await ActorIdAsync(_ct), ApplicationCommonFunctions.GetClientIp(HttpContext), _ct);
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
