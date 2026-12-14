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
    /// <summary>Lead lists (products, lead sources, billing cycles). Part of Settings: Setting.View to see, Setting.Edit to change.</summary>
    [Route(ApplicationConstants.Api.RoutePrefix + "/lead-lists")]
    [ApiController]
    public class LeadListsController : AdminControllerBase
    {
        private readonly ILeadListFunctions _leadListFunctions;

        public LeadListsController(ILoggerFunctions __loggerFunctions, ILeadListFunctions __leadListFunctions, IAuthorizationFunctions __authorizationFunctions, IApiResponse __apiResponse)
            : base(__loggerFunctions, __apiResponse, __authorizationFunctions)
        {
            _leadListFunctions = __leadListFunctions;
        }

        /// <summary>The three lists with all their values (on and off) and how many leads use each.</summary>
        [HttpGet]
        [RequirePermission(PermissionConstants.SettingView)]
        public async Task<IActionResult> GetLists(CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Setting.View
            //*************************************************************
            string _methodName = "C:LeadLists:GetLists";
            try
            {
                (List<LeadList> _result, IFunctionReturn _functionReturn) = await _leadListFunctions.GetListsAsync(_ct);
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
        public async Task<IActionResult> Create([FromBody] HttpLeadListValuePostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Setting.Edit
            //*************************************************************
            string _methodName = "C:LeadLists:Create";
            try
            {
                (LeadListValueDto _result, IFunctionReturn _functionReturn) = await _leadListFunctions.SaveAsync(null, _params, await ActorIdAsync(_ct), ClientIp, _ct);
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
        public async Task<IActionResult> Update(int id, [FromBody] HttpLeadListValuePostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Setting.Edit
            //*************************************************************
            string _methodName = "C:LeadLists:Update";
            try
            {
                (LeadListValueDto _result, IFunctionReturn _functionReturn) = await _leadListFunctions.SaveAsync(id, _params, await ActorIdAsync(_ct), ClientIp, _ct);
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
