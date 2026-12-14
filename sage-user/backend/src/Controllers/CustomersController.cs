using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.Models.Interfaces;
using SageUserApi.AppFunctions.Interfaces;
using SageUserApi.Globals;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.AppValidations;
using SageUserApi.Models;

namespace SageUserApi.Controllers
{
    /// <summary>Customers, shared by all sales users: search and add.</summary>
    [Route(ApplicationConstants.Api.RoutePrefix + "/customers")]
    [ApiController]
    public class CustomersController : SalesControllerBase
    {
        private readonly ICustomerFunctions _customerFunctions;

        public CustomersController(ILoggerFunctions __loggerFunctions, IApiResponse __apiResponse, ISalesUserContextFunctions __userContext, ICustomerFunctions __customerFunctions)
            : base(__loggerFunctions, __apiResponse, __userContext)
        {
            _customerFunctions = __customerFunctions;
        }

        /// <summary>Search customers (name, contact, email, phone, GSTIN, city). Sort: name, city, createdAtUtc.</summary>
        [HttpGet]
        public async Task<IActionResult> GetCustomers([FromQuery] CustomerFilter _filter, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Customers:GetCustomers";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_result, _functionReturn) = await _customerFunctions.GetCustomersAsync(_filter, _ct);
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
        public async Task<IActionResult> GetOptions(CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Customers:GetOptions";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_options, _functionReturn) = await _customerFunctions.GetOptionsAsync(_ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_options, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetCustomer(Guid id, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Customers:GetCustomer";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_customer, _functionReturn) = await _customerFunctions.GetCustomerAsync(id, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_customer, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>Edit a company: everything on the company page except the name (shared by every sales user).</summary>
        [HttpPut("{id:guid}")]
        public async Task<IActionResult> UpdateCustomer(Guid id, [FromBody] HttpCustomerPostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Customers:UpdateCustomer";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_customer, _functionReturn) = await _customerFunctions.UpdateCustomerAsync(id, _params, _user, ClientIp, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_customer, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>Sign-in through i2k2: search i2k2's companies (not Sage's list). cityId = an i2k2 city id (optional).</summary>
        [HttpGet("i2k2")]
        public async Task<IActionResult> SearchI2k2([FromQuery] string search, [FromQuery] string cityId, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Customers:SearchI2k2";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_companies, _functionReturn) = await _customerFunctions.SearchI2k2Async(search, cityId, _user, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_companies, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>Sign-in through i2k2: one i2k2 company's details, to fill the form.</summary>
        [HttpGet("i2k2/{i2k2CompanyId:long}")]
        public async Task<IActionResult> GetI2k2Company(long i2k2CompanyId, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Customers:GetI2k2Company";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_company, _functionReturn) = await _customerFunctions.GetI2k2CompanyAsync(i2k2CompanyId, _user, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_company, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>Sign-in through i2k2: the Sage company for an i2k2 company (linked, or added to Sage from i2k2's details).</summary>
        [HttpPost("i2k2/{i2k2CompanyId:long}")]
        public async Task<IActionResult> UseI2k2Company(long i2k2CompanyId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] HttpI2k2CompanyPostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Customers:UseI2k2Company";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_customer, _functionReturn) = await _customerFunctions.UseI2k2CompanyAsync(i2k2CompanyId, _params, _user, ClientIp, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_customer, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        [HttpPost]
        public async Task<IActionResult> CreateCustomer([FromBody] HttpCustomerPostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Customers:CreateCustomer";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_customer, _functionReturn) = await _customerFunctions.CreateCustomerAsync(_params, _user, ClientIp, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_customer, _functionReturn);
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
