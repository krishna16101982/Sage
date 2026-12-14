using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using SageAdminApi.AppFunctions;
using SageAdminApi.AppFunctions.Interfaces;
using SageAdminApi.Globals;
using SageAdminApi.Models;
using SageAdminApi.Models.HttpPost;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.Models.Interfaces;
using System;
using SageAdminApi.AppValidations;

namespace SageAdminApi.Controllers
{
    /// <summary>Order form lists (dbo.MasterValues). Part of Settings: Setting.View to see them, Setting.Edit to change them.</summary>
    [Route(ApplicationConstants.Api.RoutePrefix + "/masters")]
    [ApiController]
    public class MastersController : AdminControllerBase
    {
        private readonly IMasterValueFunctions _masterValueFunctions;

        public MastersController(ILoggerFunctions __loggerFunctions, IMasterValueFunctions __masterValueFunctions, IAuthorizationFunctions __authorizationFunctions, IApiResponse __apiResponse)
            : base(__loggerFunctions, __apiResponse, __authorizationFunctions)
        {
            _masterValueFunctions = __masterValueFunctions;
        }

        /// <summary>Every list with all its values (active and turned off), defaults marked, and how many orders use each.</summary>
        [HttpGet]
        [RequirePermission(PermissionConstants.SettingView)]
        public async Task<IActionResult> GetLists(CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Setting.View
            //*************************************************************
            string _methodName = "C:Masters:GetLists";
            try
            {
                (List<MasterList> _result, IFunctionReturn _functionReturn) = await _masterValueFunctions.GetListsAsync(_ct);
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

        [HttpPost]
        [RequirePermission(PermissionConstants.SettingEdit)]
        public async Task<IActionResult> Create([FromBody] HttpMasterValuePostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Setting.Edit
            //*************************************************************
            string _methodName = "C:Masters:Create";
            try
            {
                (MasterValueDto _result, IFunctionReturn _functionReturn) = await _masterValueFunctions.SaveAsync(null, _params, await ActorIdAsync(_ct), ClientIp, _ct);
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

        [HttpPut("{id:int}")]
        [RequirePermission(PermissionConstants.SettingEdit)]
        public async Task<IActionResult> Update(int id, [FromBody] HttpMasterValuePostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Setting.Edit
            //*************************************************************
            string _methodName = "C:Masters:Update";
            try
            {
                (MasterValueDto _result, IFunctionReturn _functionReturn) = await _masterValueFunctions.SaveAsync(id, _params, await ActorIdAsync(_ct), ClientIp, _ct);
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
