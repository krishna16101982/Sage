using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using SageAdminApi.AppFunctions;
using SageAdminApi.Globals;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.CompanyApi;
using SageCommonLib.Models.Interfaces;

namespace SageAdminApi.Controllers
{
    /// <summary>
    /// The i2k2 company API that Sage searches companies in and adds companies to (CompanyApi settings). Check logs in with
    /// the configured account and says whether it worked; the login token itself is never returned.
    /// </summary>
    [Route(ApplicationConstants.Api.RoutePrefix + "/company-api")]
    [ApiController]
    public class CompanyApiController : AdminControllerBase
    {
        private readonly ICompanyApiClient _companyApi;

        public CompanyApiController(ILoggerFunctions __loggerFunctions, IApiResponse __apiResponse, ICompanyApiClient __companyApi)
            : base(__loggerFunctions, __apiResponse)
        {
            _companyApi = __companyApi;
        }

        /// <summary>Logs in again now (force) and reports the result: 200 either way, with connected true / false and why.</summary>
        [HttpGet("check")]
        [RequirePermission(PermissionConstants.SettingView)]
        public async Task<IActionResult> Check(CancellationToken _ct)
        {
            var _result = new CompanyApiCheckDto { Configured = _companyApi.IsConfigured };
            if (!_result.Configured)
            {
                _result.Message = "The company API is not set up: fill in the CompanyApi settings (companyapi-endpoints.json and appsettings.Local.json).";
                return Ok(_apiResponse.Success(_result, _result.Message, "200"));
            }
            try
            {
                CompanyApiLogin _login = await _companyApi.LoginAsync(true, _ct);
                _result.Connected = true;
                _result.UserId = _login.UserId;
                _result.Name = _login.Name;
                _result.Email = _login.Email;
                _result.IsManager = _login.IsManager;
                _result.LoggedInAtUtc = _login.LoggedInAtUtc;
                _result.Message = "Logged in to the company API.";
            }
            catch (CompanyApiException ex)
            {
                _loggerFunctions.Error("C:CompanyApi:Check", ex.Message, ex);
                _result.Message = ex.Message;
                _result.ResponseCode = ex.ResponseCode;
                _result.HttpStatus = ex.HttpStatus;
            }
            return Ok(_apiResponse.Success(_result, _result.Message, "200"));
        }
    }

    /// <summary>GET api/admin/company-api/check.</summary>
    public class CompanyApiCheckDto
    {
        public bool Configured { get; set; }
        public bool Connected { get; set; }
        public string Message { get; set; } = string.Empty;
        public string UserId { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public bool IsManager { get; set; }
        public DateTime? LoggedInAtUtc { get; set; }
        /// <summary>The API's response_code when it refused.</summary>
        public int? ResponseCode { get; set; }
        /// <summary>The HTTP status when the server answered with an error page (404 = wrong address).</summary>
        public int? HttpStatus { get; set; }
    }
}
