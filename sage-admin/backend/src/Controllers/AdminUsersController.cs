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
    /// <summary>Admin Panel accounts.</summary>
    [Route(ApplicationConstants.Api.RoutePrefix + "/users")]
    [ApiController]
    public class AdminUsersController : AdminControllerBase
    {
        private readonly IAdminUserFunctions _adminUserFunctions;

        public AdminUsersController(ILoggerFunctions __loggerFunctions, IAdminUserFunctions __adminUserFunctions, IAuthorizationFunctions __authorizationFunctions, IApiResponse __apiResponse)
            : base(__loggerFunctions, __apiResponse, __authorizationFunctions)
        {
            _adminUserFunctions = __adminUserFunctions;
        }

        /// <summary>Paged list: search, status, groupId, sort.</summary>
        [HttpGet]
        [RequirePermission(PermissionConstants.AdminUserView)]
        public async Task<IActionResult> GetAdminUsers([FromQuery] AdminUserFilter _filter, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: AdminUser.View
            //*************************************************************
            string _methodName = "C:AdminUsers:GetAdminUsers";
            try
            {
                (PagedResult<AdminUserDto> _result, IFunctionReturn _functionReturn) = await _adminUserFunctions.GetAdminUsersAsync(_filter, _ct);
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

        /// <summary>Active permission groups, for the group drop-down (does not need Group.View).</summary>
        [HttpGet]
        [Route("groups")]
        [RequirePermission(PermissionConstants.AdminUserView)]
        public async Task<IActionResult> GetGroupOptions(CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: AdminUser.View
            //*************************************************************
            string _methodName = "C:AdminUsers:GetGroupOptions";
            try
            {
                (List<GroupOption> _result, IFunctionReturn _functionReturn) = await _adminUserFunctions.GetGroupOptionsAsync(_ct);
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
        [RequirePermission(PermissionConstants.AdminUserView)]
        public async Task<IActionResult> GetAdminUser(Guid id, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: AdminUser.View
            //*************************************************************
            string _methodName = "C:AdminUsers:GetAdminUser";
            try
            {
                (AdminUserDto _result, IFunctionReturn _functionReturn) = await _adminUserFunctions.GetAdminUserAsync(id, _ct);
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

        /// <summary>Create an admin user with a group and a temporary password.</summary>
        [HttpPost]
        [RequirePermission(PermissionConstants.AdminUserAdd)]
        public async Task<IActionResult> CreateAdminUser([FromBody] HttpAdminUserPostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: AdminUser.Add
            //*************************************************************
            string _methodName = "C:AdminUsers:CreateAdminUser";
            try
            {
                (AdminUserDto _result, IFunctionReturn _functionReturn) = await _adminUserFunctions.CreateAdminUserAsync(_params, await ActorIdAsync(_ct), ClientIp, _ct);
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

        /// <summary>Edit details and group. The username never changes.</summary>
        [HttpPut]
        [Route("{id:guid}")]
        [RequirePermission(PermissionConstants.AdminUserEdit)]
        public async Task<IActionResult> UpdateAdminUser(Guid id, [FromBody] HttpAdminUserPutParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: AdminUser.Edit
            //*************************************************************
            string _methodName = "C:AdminUsers:UpdateAdminUser";
            try
            {
                (AdminUserDto _result, IFunctionReturn _functionReturn) = await _adminUserFunctions.UpdateAdminUserAsync(id, _params, await ActorIdAsync(_ct), ClientIp, _ct);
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

        /// <summary>Activate (also clears a lockout) or deactivate (ends their sessions).</summary>
        [HttpPut]
        [Route("{id:guid}/status")]
        [RequirePermission(PermissionConstants.AdminUserChangeStatus)]
        public async Task<IActionResult> SetStatus(Guid id, [FromBody] HttpUserStatusParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: AdminUser.ChangeStatus
            //*************************************************************
            string _methodName = "C:AdminUsers:SetStatus";
            try
            {
                (AdminUserDto _result, IFunctionReturn _functionReturn) = await _adminUserFunctions.SetStatusAsync(id, _params, await ActorIdAsync(_ct), ClientIp, _ct);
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

        /// <summary>Set a temporary password for another admin user; they must change it at next sign-in.</summary>
        [HttpPost]
        [Route("{id:guid}/reset-password")]
        [RequirePermission(PermissionConstants.AdminUserResetPassword)]
        public async Task<IActionResult> ResetPassword(Guid id, [FromBody] HttpSalesUserPasswordParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: AdminUser.ResetPassword
            //*************************************************************
            string _methodName = "C:AdminUsers:ResetPassword";
            try
            {
                IFunctionReturn _functionReturn = await _adminUserFunctions.ResetPasswordAsync(id, _params, await ActorIdAsync(_ct), ClientIp, _ct);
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
