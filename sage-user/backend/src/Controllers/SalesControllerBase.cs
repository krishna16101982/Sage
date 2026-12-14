using System;
using System.IdentityModel.Tokens.Jwt;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.Globals;
using SageCommonLib.Models;
using SageCommonLib.Models.Interfaces;
using SageUserApi.AppFunctions.Interfaces;
using SageUserApi.AppValidations;
using SageUserApi.Models;

namespace SageUserApi.Controllers
{
    /// <summary>Shared plumbing for the signed-in sales screens: the current sales user (CurrentUserAsync) and the "good return"
    /// envelope (SuccessResult). Each action is written out the same way (ixcheck style): permission comment, _methodName,
    /// try { user; call the function; if (Status == false) error else good return } catch -> 500.</summary>
    public abstract class SalesControllerBase : ControllerBase
    {
        protected readonly ILoggerFunctions _loggerFunctions;
        protected readonly IApiResponse _apiResponse;
        private readonly ISalesUserContextFunctions _userContext;

        protected SalesControllerBase(ILoggerFunctions __loggerFunctions, IApiResponse __apiResponse, ISalesUserContextFunctions __userContext)
        {
            _loggerFunctions = __loggerFunctions;
            _apiResponse = __apiResponse;
            _userContext = __userContext;
        }

        protected string ClientIp => ApplicationCommonFunctions.GetClientIp(HttpContext);

        /// <summary>
        /// The signed-in, active sales user of the access token. When there is none, _denied is the 401 answer to return.
        /// </summary>
        protected async Task<(SalesUserContext user, IActionResult denied)> CurrentUserAsync(string _methodName, CancellationToken _ct)
        {
            if (!Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out Guid _publicId)) return (null, Unauthorized());
            SalesUserContext _user = await _userContext.GetAsync(_publicId, _ct);
            if (_user == null)
                return (null, ApplicationCommonFunctions.ErrorResult(_apiResponse,
                    FunctionReturn.Fail(Constants.ReturnMessageTypes.TokenError, Constants.TokenMessages.UnAuthorizedAccess, Constants.HttpStatusCodes.Unauthorized, _methodName)));
            return (_user, null);
        }

        /// <summary>
        /// The "good return" of an action: the common envelope with the function's status code (200 when it sets none) and
        /// its first message ("OK" when it has none).
        /// </summary>
        protected IActionResult SuccessResult<T>(T _data, IFunctionReturn _functionReturn)
        {
            string _message = _functionReturn.Message != null && _functionReturn.Message.Count > 0 ? _functionReturn.Message[0] : "OK";
            string _httpStatus = string.IsNullOrEmpty(_functionReturn.HttpStatusCode) ? Constants.HttpStatusCodes.Ok : _functionReturn.HttpStatusCode;
            int _status = int.TryParse(_httpStatus, out int _parsed) ? _parsed : 200;
            return new ObjectResult(_apiResponse.Success(_data, _message, _httpStatus)) { StatusCode = _status };
        }
    }
}
