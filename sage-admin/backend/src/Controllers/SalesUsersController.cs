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
    /// <summary>User Panel accounts (sales persons / sales managers), managed from the Admin Panel.</summary>
    [Route(ApplicationConstants.Api.RoutePrefix + "/sales-users")]
    [ApiController]
    public class SalesUsersController : AdminControllerBase
    {
        private readonly ISalesUserFunctions _salesUserFunctions;

        public SalesUsersController(ILoggerFunctions __loggerFunctions, ISalesUserFunctions __salesUserFunctions, IAuthorizationFunctions __authorizationFunctions, IApiResponse __apiResponse)
            : base(__loggerFunctions, __apiResponse, __authorizationFunctions)
        {
            _salesUserFunctions = __salesUserFunctions;
        }

        /// <summary>Paged list: search, role, status, managerId (a manager's team), sort.</summary>
        [HttpGet]
        [RequirePermission(PermissionConstants.SalesUserView)]
        public async Task<IActionResult> GetSalesUsers([FromQuery] SalesUserFilter _filter, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: SalesUser.View
            //*************************************************************
            string _methodName = "C:SalesUsers:GetSalesUsers";
            try
            {
                (PagedResult<SalesUserDto> _result, IFunctionReturn _functionReturn) = await _salesUserFunctions.GetSalesUsersAsync(_filter, _ct);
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

        /// <summary>
        /// History of sales users, newest first: created, activated / deactivated, manager and role changes, edits and
        /// cancellation-request permission, made in the Admin Panel or by the sales manager in the User Panel.
        /// salesUserId = one person; empty = everyone. One page at a time (page, pageSize), newest first.
        /// </summary>
        [HttpGet]
        [Route("history")]
        [RequirePermission(PermissionConstants.SalesUserView)]
        public async Task<IActionResult> GetHistory([FromQuery] Guid? salesUserId, [FromQuery] HttpPaging _paging, [FromServices] ISalesUserHistoryFunctions _history, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: SalesUser.View
            //*************************************************************
            string _methodName = "C:SalesUsers:GetHistory";
            try
            {
                (PagedResult<SalesUserHistoryEntry> _result, IFunctionReturn _functionReturn) = await _history.GetHistoryAsync(salesUserId, _paging, _ct);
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

        /// <summary>Active sales managers, for the manager drop-down.</summary>
        [HttpGet]
        [Route("managers")]
        [RequirePermission(PermissionConstants.SalesUserView)]
        public async Task<IActionResult> GetManagers(CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: SalesUser.View
            //*************************************************************
            string _methodName = "C:SalesUsers:GetManagers";
            try
            {
                (List<SalesManagerOption> _result, IFunctionReturn _functionReturn) = await _salesUserFunctions.GetManagersAsync(_ct);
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

        [HttpGet]
        [Route("{id:guid}")]
        [RequirePermission(PermissionConstants.SalesUserView)]
        public async Task<IActionResult> GetSalesUser(Guid id, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: SalesUser.View
            //*************************************************************
            string _methodName = "C:SalesUsers:GetSalesUser";
            try
            {
                (SalesUserDto _result, IFunctionReturn _functionReturn) = await _salesUserFunctions.GetSalesUserAsync(id, _ct);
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

        /// <summary>Create a sales person (needs a manager) or a sales manager, with a temporary password.</summary>
        [HttpPost]
        [RequirePermission(PermissionConstants.SalesUserAdd)]
        public async Task<IActionResult> CreateSalesUser([FromBody] HttpSalesUserPostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: SalesUser.Add
            //*************************************************************
            string _methodName = "C:SalesUsers:CreateSalesUser";
            try
            {
                (SalesUserDto _result, IFunctionReturn _functionReturn) = await _salesUserFunctions.CreateSalesUserAsync(_params, await ActorIdAsync(_ct), ClientIp, _ct);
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

        /// <summary>Edit details, role and manager. The username never changes.</summary>
        [HttpPut]
        [Route("{id:guid}")]
        [RequirePermission(PermissionConstants.SalesUserEdit)]
        public async Task<IActionResult> UpdateSalesUser(Guid id, [FromBody] HttpSalesUserPutParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: SalesUser.Edit
            //*************************************************************
            string _methodName = "C:SalesUsers:UpdateSalesUser";
            try
            {
                (SalesUserDto _result, IFunctionReturn _functionReturn) = await _salesUserFunctions.UpdateSalesUserAsync(id, _params, await ActorIdAsync(_ct), ClientIp, _ct);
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

        /// <summary>Activate (also clears a lockout) or deactivate.</summary>
        [HttpPut]
        [Route("{id:guid}/status")]
        [RequirePermission(PermissionConstants.SalesUserChangeStatus)]
        public async Task<IActionResult> SetStatus(Guid id, [FromBody] HttpSalesUserStatusParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: SalesUser.ChangeStatus
            //*************************************************************
            string _methodName = "C:SalesUsers:SetStatus";
            try
            {
                (SalesUserDto _result, IFunctionReturn _functionReturn) = await _salesUserFunctions.SetStatusAsync(id, _params, await ActorIdAsync(_ct), ClientIp, _ct);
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

        /// <summary>Set a temporary password; the user must change it at next sign-in.</summary>
        [HttpPost]
        [Route("{id:guid}/reset-password")]
        [RequirePermission(PermissionConstants.SalesUserResetPassword)]
        public async Task<IActionResult> ResetPassword(Guid id, [FromBody] HttpSalesUserPasswordParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: SalesUser.ResetPassword
            //*************************************************************
            string _methodName = "C:SalesUsers:ResetPassword";
            try
            {
                IFunctionReturn _functionReturn = await _salesUserFunctions.ResetPasswordAsync(id, _params, await ActorIdAsync(_ct), ClientIp, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult<object>(null, _functionReturn);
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
