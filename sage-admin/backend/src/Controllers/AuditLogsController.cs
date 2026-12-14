using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using SageAdminApi.AppFunctions;
using SageAdminApi.AppFunctions.Interfaces;
using SageAdminApi.AppValidations;
using SageAdminApi.Globals;
using SageAdminApi.Models;
using SageAdminApi.Models.Filter;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.Models.Interfaces;
using SageCommonLib.Models.Paging;

namespace SageAdminApi.Controllers
{
    /// <summary>The audit log (read-only): who changed what, when, from where, with the values before and after.</summary>
    [Route(ApplicationConstants.Api.RoutePrefix + "/audit-logs")]
    [ApiController]
    public class AuditLogsController : AdminControllerBase
    {
        private readonly IAuditLogFunctions _auditLogFunctions;

        public AuditLogsController(ILoggerFunctions __loggerFunctions, IAuditLogFunctions __auditLogFunctions, IApiResponse __apiResponse)
            : base(__loggerFunctions, __apiResponse)
        {
            _auditLogFunctions = __auditLogFunctions;
        }

        /// <summary>Newest first. Filters: search, entityType, action, actorType (admin|sales|system), actorId, from, to; paging.</summary>
        [HttpGet]
        [RequirePermission(PermissionConstants.AuditLogView)]
        public async Task<IActionResult> GetAuditLogs([FromQuery] AuditLogFilter _filter, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: AuditLog.View
            //*************************************************************
            string _methodName = "C:AuditLogs:GetAuditLogs";
            try
            {
                (PagedResult<AuditLogItem> _result, IFunctionReturn _functionReturn) = await _auditLogFunctions.GetAuditLogsAsync(_filter, _ct);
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

        /// <summary>Entity types, actions and admin users that appear in the log, for the filters.</summary>
        [HttpGet("options")]
        [RequirePermission(PermissionConstants.AuditLogView)]
        public async Task<IActionResult> GetOptions(CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: AuditLog.View
            //*************************************************************
            string _methodName = "C:AuditLogs:GetOptions";
            try
            {
                (AuditLogOptions _result, IFunctionReturn _functionReturn) = await _auditLogFunctions.GetOptionsAsync(_ct);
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

        /// <summary>One entry with its old and new values.</summary>
        [HttpGet("{id:long}")]
        [RequirePermission(PermissionConstants.AuditLogView)]
        public async Task<IActionResult> GetAuditLog(long id, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: AuditLog.View
            //*************************************************************
            string _methodName = "C:AuditLogs:GetAuditLog";
            try
            {
                (AuditLogDetail _result, IFunctionReturn _functionReturn) = await _auditLogFunctions.GetAuditLogAsync(id, _ct);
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
