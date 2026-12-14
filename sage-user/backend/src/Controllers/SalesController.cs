using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.Models.Interfaces;
using SageCommonLib.Models.Paging;
using SageUserApi.AppFunctions.Interfaces;
using SageUserApi.Globals;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.AppValidations;
using SageUserApi.Models;

namespace SageUserApi.Controllers
{
    /// <summary>Record sales, list my / my team's sales, cancel a sale.</summary>
    [Route(ApplicationConstants.Api.RoutePrefix + "/sales")]
    [ApiController]
    public class SalesController : SalesControllerBase
    {
        private readonly ISaleFunctions _saleFunctions;

        public SalesController(ILoggerFunctions __loggerFunctions, IApiResponse __apiResponse, ISalesUserContextFunctions __userContext, ISaleFunctions __saleFunctions)
            : base(__loggerFunctions, __apiResponse, __userContext)
        {
            _saleFunctions = __saleFunctions;
        }

        /// <summary>scope=mine (default) or team (managers). Filters: sellerId (team), search, status, soldFrom, soldTo.
        /// Sort: soldAt, saleNumber, customer, product, saleAmount, renewalDate.</summary>
        [HttpGet]
        public async Task<IActionResult> GetSales([FromQuery] SaleFilter _filter, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Sales:GetSales";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_result, _functionReturn) = await _saleFunctions.GetSalesAsync(_filter, _user, _ct);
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

        /// <summary>The signed-in manager's team (for the Team sales filter).</summary>
        [HttpGet("team-members")]
        public async Task<IActionResult> GetTeamMembers(CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Sales:GetTeamMembers";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_members, _functionReturn) = await _saleFunctions.GetTeamMembersAsync(_user, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_members, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>A sales manager adds a sales person to their own team (temporary password, changed at first sign-in). 201 with the member.</summary>
        [HttpPost("team-members")]
        public async Task<IActionResult> CreateTeamMember([FromBody] HttpTeamMemberPostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Sales:CreateTeamMember";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_member, _functionReturn) = await _saleFunctions.CreateTeamMemberAsync(_params, _user, ClientIp, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_member, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>A sales manager activates or deactivates a member of their own team.</summary>
        [HttpPut("team-members/{id:guid}/status")]
        public async Task<IActionResult> SetTeamMemberStatus(Guid id, [FromBody] HttpTeamMemberStatusParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Sales:SetTeamMemberStatus";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_member, _functionReturn) = await _saleFunctions.SetTeamMemberStatusAsync(id, _params, _user, ClientIp, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_member, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetSale(Guid id, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Sales:GetSale";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_sale, _functionReturn) = await _saleFunctions.GetSaleAsync(id, _user, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_sale, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        [HttpPost]
        public async Task<IActionResult> CreateSale([FromBody] HttpSalePostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Sales:CreateSale";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_sale, _functionReturn) = await _saleFunctions.CreateSaleAsync(_params, _user, ClientIp, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_sale, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>Cancel a sale directly: sales managers only (their own sales and their team's).</summary>
        [HttpPost("{id:guid}/cancel")]
        public async Task<IActionResult> CancelSale(Guid id, [FromBody] HttpSaleCancelParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Sales:CancelSale";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_sale, _functionReturn) = await _saleFunctions.CancelSaleAsync(id, _params, _user, ClientIp, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_sale, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>A sales person asks their manager to cancel one of their own sales (only when the manager allowed it).</summary>
        [HttpPost("{id:guid}/cancel-request")]
        public async Task<IActionResult> RequestCancel(Guid id, [FromBody] HttpSaleCancelParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Sales:RequestCancel";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_request, _functionReturn) = await _saleFunctions.CreateCancelRequestAsync(id, _params, _user, ClientIp, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_request, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>Cancellation requests: a manager sees their team's, a sales person their own. status=Pending|Approved|Rejected.
        /// One page at a time (page, pageSize), waiting requests first.</summary>
        [HttpGet("cancel-requests")]
        public async Task<IActionResult> GetCancelRequests([FromQuery] string status, [FromQuery] HttpPaging _paging, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Sales:GetCancelRequests";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_requests, _functionReturn) = await _saleFunctions.GetCancelRequestsAsync(status, _paging, _user, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_requests, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>The manager approves a request: the sale is cancelled.</summary>
        [HttpPost("cancel-requests/{id:guid}/approve")]
        public async Task<IActionResult> ApproveCancel(Guid id, [FromBody] HttpCancelDecisionParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Sales:ApproveCancel";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_request, _functionReturn) = await _saleFunctions.DecideCancelRequestAsync(id, true, _params, _user, ClientIp, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_request, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>The manager rejects a request: the sale stays active.</summary>
        [HttpPost("cancel-requests/{id:guid}/reject")]
        public async Task<IActionResult> RejectCancel(Guid id, [FromBody] HttpCancelDecisionParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Sales:RejectCancel";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_request, _functionReturn) = await _saleFunctions.DecideCancelRequestAsync(id, false, _params, _user, ClientIp, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_request, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>The manager allows (or stops) a team member asking for cancellations.</summary>
        [HttpPut("team-members/{id:guid}/cancel-permission")]
        public async Task<IActionResult> SetCancelPermission(Guid id, [FromBody] HttpCancelPermissionParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Sales:SetCancelPermission";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_member, _functionReturn) = await _saleFunctions.SetCancelPermissionAsync(id, _params, _user, ClientIp, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_member, _functionReturn);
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
