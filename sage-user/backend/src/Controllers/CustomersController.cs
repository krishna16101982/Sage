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
        public Task<IActionResult> GetCustomers([FromQuery] CustomerFilter _filter, CancellationToken _ct) => WithUserAsync("C:Customers:GetCustomers", async _ =>
        {
            var (_result, _fr) = await _customerFunctions.GetCustomersAsync(_filter, _ct);
            return Result(_result, _fr);
        }, _ct);

        /// <summary>The company page's drop-downs: company for, client type, distributor, industry, business type, type of customer, sales users.</summary>
        [HttpGet("options")]
        public Task<IActionResult> GetOptions(CancellationToken _ct) => WithUserAsync("C:Customers:GetOptions", async _ =>
        {
            var (_options, _fr) = await _customerFunctions.GetOptionsAsync(_ct);
            return Result(_options, _fr);
        }, _ct);

        [HttpGet("{id:guid}")]
        public Task<IActionResult> GetCustomer(Guid id, CancellationToken _ct) => WithUserAsync("C:Customers:GetCustomer", async _ =>
        {
            var (_customer, _fr) = await _customerFunctions.GetCustomerAsync(id, _ct);
            return Result(_customer, _fr);
        }, _ct);

        /// <summary>Edit a company: everything on the company page except the name (shared by every sales user).</summary>
        [HttpPut("{id:guid}")]
        public Task<IActionResult> UpdateCustomer(Guid id, [FromBody] HttpCustomerPostParams _params, CancellationToken _ct) => WithUserAsync("C:Customers:UpdateCustomer", async _user =>
        {
            var (_customer, _fr) = await _customerFunctions.UpdateCustomerAsync(id, _params, _user, ClientIp, _ct);
            return Result(_customer, _fr);
        }, _ct);

        /// <summary>Sign-in through i2k2: search i2k2's companies (not Sage's list). cityId = an i2k2 city id (optional).</summary>
        [HttpGet("i2k2")]
        public Task<IActionResult> SearchI2k2([FromQuery] string search, [FromQuery] string cityId, CancellationToken _ct) => WithUserAsync("C:Customers:SearchI2k2", async _user =>
        {
            var (_companies, _fr) = await _customerFunctions.SearchI2k2Async(search, cityId, _user, _ct);
            return Result(_companies, _fr);
        }, _ct);

        /// <summary>Sign-in through i2k2: one i2k2 company's details, to fill the form.</summary>
        [HttpGet("i2k2/{i2k2CompanyId:long}")]
        public Task<IActionResult> GetI2k2Company(long i2k2CompanyId, CancellationToken _ct) => WithUserAsync("C:Customers:GetI2k2Company", async _user =>
        {
            var (_company, _fr) = await _customerFunctions.GetI2k2CompanyAsync(i2k2CompanyId, _user, _ct);
            return Result(_company, _fr);
        }, _ct);

        /// <summary>Sign-in through i2k2: the Sage company for an i2k2 company (linked, or added to Sage from i2k2's details).</summary>
        [HttpPost("i2k2/{i2k2CompanyId:long}")]
        public Task<IActionResult> UseI2k2Company(long i2k2CompanyId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] HttpI2k2CompanyPostParams _params, CancellationToken _ct) => WithUserAsync("C:Customers:UseI2k2Company", async _user =>
        {
            var (_customer, _fr) = await _customerFunctions.UseI2k2CompanyAsync(i2k2CompanyId, _params, _user, ClientIp, _ct);
            return Result(_customer, _fr);
        }, _ct);

        [HttpPost]
        public Task<IActionResult> CreateCustomer([FromBody] HttpCustomerPostParams _params, CancellationToken _ct) => WithUserAsync("C:Customers:CreateCustomer", async _user =>
        {
            var (_customer, _fr) = await _customerFunctions.CreateCustomerAsync(_params, _user, ClientIp, _ct);
            return Result(_customer, _fr);
        }, _ct);
    }
}
