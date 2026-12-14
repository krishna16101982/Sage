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
using SageAdminApi.Models.HttpPost;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.Models;
using SageCommonLib.Models.Interfaces;
using SageCommonLib.Models.Paging;

namespace SageAdminApi.Controllers
{
    /// <summary>Customers (shared with the User Panel): list, add, edit.</summary>
    [Route(ApplicationConstants.Api.RoutePrefix + "/customers")]
    [ApiController]
    public class CustomersController : AdminControllerBase
    {
        private readonly ICustomerFunctions _customerFunctions;

        public CustomersController(ILoggerFunctions __loggerFunctions, ICustomerFunctions __customerFunctions, IAuthorizationFunctions __authorizationFunctions, IApiResponse __apiResponse)
            : base(__loggerFunctions, __apiResponse, __authorizationFunctions)
        {
            _customerFunctions = __customerFunctions;
        }

        /// <summary>Paged list: search (name, contact, email, phone, GSTIN, city), sortBy name / city / createdAtUtc.</summary>
        [HttpGet]
        [RequirePermission(PermissionConstants.CustomerView)]
        public async Task<IActionResult> GetCustomers([FromQuery] CustomerFilter _filter, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Customer.View
            //*************************************************************
            string _methodName = "C:Customers:GetCustomers";
            try
            {
                (PagedResult<CustomerDto> _result, IFunctionReturn _functionReturn) = await _customerFunctions.GetCustomersAsync(_filter, _ct);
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

        /// <summary>The company page's drop-downs: company for, client type, distributor, industry, business type, type of customer, sales users.</summary>
        [HttpGet("options")]
        [RequirePermission(PermissionConstants.CustomerView)]
        public async Task<IActionResult> GetOptions(CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Customer.View
            //*************************************************************
            string _methodName = "C:Customers:GetOptions";
            try
            {
                (CompanyOptions _result, IFunctionReturn _functionReturn) = await _customerFunctions.GetOptionsAsync(_ct);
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

        [HttpGet("{id:guid}")]
        [RequirePermission(PermissionConstants.CustomerView)]
        public async Task<IActionResult> GetCustomer(Guid id, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Customer.View
            //*************************************************************
            string _methodName = "C:Customers:GetCustomer";
            try
            {
                (CustomerDto _result, IFunctionReturn _functionReturn) = await _customerFunctions.GetCustomerAsync(id, _ct);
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
        [RequirePermission(PermissionConstants.CustomerAdd)]
        public async Task<IActionResult> CreateCustomer([FromBody] HttpCustomerPostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Customer.Add
            //*************************************************************
            string _methodName = "C:Customers:CreateCustomer";
            try
            {
                (CustomerDto _result, IFunctionReturn _functionReturn) = await _customerFunctions.CreateCustomerAsync(_params, await ActorIdAsync(_ct), ClientIp, _ct);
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

        [HttpPut("{id:guid}")]
        [RequirePermission(PermissionConstants.CustomerEdit)]
        public async Task<IActionResult> UpdateCustomer(Guid id, [FromBody] HttpCustomerPostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Customer.Edit
            //*************************************************************
            string _methodName = "C:Customers:UpdateCustomer";
            try
            {
                (CustomerDto _result, IFunctionReturn _functionReturn) = await _customerFunctions.UpdateCustomerAsync(id, _params, await ActorIdAsync(_ct), ClientIp, _ct);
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
