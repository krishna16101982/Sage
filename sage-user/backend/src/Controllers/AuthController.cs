using System;
using System.IdentityModel.Tokens.Jwt;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.Models.Interfaces;
using SageUserApi.AppFunctions.Interfaces;
using SageUserApi.AppValidations;
using SageUserApi.Globals;
using SageUserApi.Models;
using SageUserApi.Models.HttpPost;

namespace SageUserApi.Controllers
{
    /// <summary>User Panel sign-in for sales users. The refresh token travels only in an HttpOnly cookie.</summary>
    [Route(ApplicationConstants.Api.RoutePrefix + "/auth")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthFunctions _authFunctions;
        private readonly ILoggerFunctions _loggerFunctions;
        private readonly IApiResponse _apiResponse;
        private readonly AuthSettings _authSettings;
        private readonly ILoginSourceFunctions _loginSource;

        public AuthController(ILoggerFunctions __loggerFunctions, IAuthFunctions __authFunctions, IApiResponse __apiResponse, IOptions<AuthSettings> __authSettings,
            ILoginSourceFunctions __loginSource)
        {
            _loginSource = __loginSource;
            _loggerFunctions = __loggerFunctions;
            _authFunctions = __authFunctions;
            _apiResponse = __apiResponse;
            _authSettings = __authSettings.Value;
        }

        #region Helpers

        private CookieOptions CookieOptions(DateTime? _expiresUtc) => new CookieOptions
        {
            HttpOnly = true,
            Secure = _authSettings.RefreshCookieSecure,
            SameSite = Enum.TryParse(_authSettings.RefreshCookieSameSite, true, out SameSiteMode _mode) ? _mode : SameSiteMode.Lax,
            Path = ApplicationConstants.Auth.RefreshCookiePath,
            Expires = _expiresUtc.HasValue ? new DateTimeOffset(DateTime.SpecifyKind(_expiresUtc.Value, DateTimeKind.Utc)) : null
        };

        private void SetRefreshCookie(AuthResult _result) => Response.Cookies.Append(ApplicationConstants.Auth.RefreshCookieName, _result.RefreshToken, CookieOptions(_result.RefreshTokenExpiresAtUtc));
        private void ClearRefreshCookie() => Response.Cookies.Delete(ApplicationConstants.Auth.RefreshCookieName, CookieOptions(null));
        private string RefreshCookie => Request.Cookies[ApplicationConstants.Auth.RefreshCookieName];
        private string UserAgent => Request.Headers["User-Agent"].ToString();
        private string ClientIp => ApplicationCommonFunctions.GetClientIp(HttpContext);
        private bool TryGetUserId(out Guid _id) => Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out _id);

        #endregion

        /// <summary>What the sign-in page shows: where the password is checked (Admin Panel > Settings > User Panel sign-in,
        /// or AuthSettings:LoginSource when the server forces it) and whether Sage offers change / forgot password (not with i2k2).</summary>
        [HttpGet("options")]
        [AllowAnonymous]
        public async Task<IActionResult> Options(CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: AllowAnonymous
            //*************************************************************
            string _methodName = "C:Auth:Options";
            try
            {
                string _source = await _loginSource.GetAsync(_ct);
                //good return
                return Ok(_apiResponse.Success(new AuthOptionsResponse
                {
                    LoginSource = _source,
                    CanChangePassword = _source != ApplicationConstants.LoginSources.CompanyApi
                }));
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>Sales user sign-in (password checked where AuthSettings:LoginSource says). Returns the access token and
        /// user; sets the refresh-token cookie.</summary>
        [HttpPost("login")]
        [AllowAnonymous]
        [EnableRateLimiting(ApplicationConstants.Auth.RateLimitPolicy)]
        public async Task<IActionResult> Login([FromBody] HttpLoginPostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: AllowAnonymous
            //*************************************************************
            string _methodName = "C:Auth:Login";
            try
            {
                (AuthResult _result, IFunctionReturn _functionReturn) = await _authFunctions.LoginAsync(_params, ClientIp, UserAgent, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    SetRefreshCookie(_result);
                    return Ok(_apiResponse.Success(_result.Response));
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>Exchange the refresh cookie for a new access token; the refresh token is rotated.</summary>
        [HttpPost("refresh-token")]
        [AllowAnonymous]
        [EnableRateLimiting(ApplicationConstants.Auth.RateLimitPolicy)]
        public async Task<IActionResult> RefreshToken(CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: AllowAnonymous
            //*************************************************************
            string _methodName = "C:Auth:RefreshToken";
            try
            {
                (AuthResult _result, IFunctionReturn _functionReturn) = await _authFunctions.RefreshAsync(RefreshCookie, ClientIp, UserAgent, _ct);
                if (_functionReturn.Status == false)
                {
                    ClearRefreshCookie();
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                SetRefreshCookie(_result);
                return Ok(_apiResponse.Success(_result.Response));
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>End this session (revokes the refresh-token family) and clear the cookie. Idempotent.</summary>
        [HttpPost("logout")]
        [AllowAnonymous]
        public async Task<IActionResult> Logout(CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: AllowAnonymous
            //*************************************************************
            string _methodName = "C:Auth:Logout";
            try
            {
                IFunctionReturn _functionReturn = await _authFunctions.LogoutAsync(RefreshCookie, _ct);
                ClearRefreshCookie();
                return _functionReturn.Status ? Ok(_apiResponse.Success<object>(null, _functionReturn.Message[0])) : ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>Emails a one-time reset link. Always the same answer, so it does not reveal which emails have an account.</summary>
        [HttpPost("forgot-password")]
        [AllowAnonymous]
        [EnableRateLimiting(ApplicationConstants.Auth.RateLimitPolicy)]
        public async Task<IActionResult> ForgotPassword([FromBody] HttpForgotPasswordPostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: AllowAnonymous
            //*************************************************************
            string _methodName = "C:Auth:ForgotPassword";
            try
            {
                IFunctionReturn _functionReturn = await _authFunctions.ForgotPasswordAsync(_params?.Email, ClientIp, _ct);
                return _functionReturn.Status ? Ok(_apiResponse.Success<object>(null, _functionReturn.Message[0])) : ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>Sets a new password from the emailed link (single use, 30 minutes). Every session ends.</summary>
        [HttpPost("reset-password")]
        [AllowAnonymous]
        [EnableRateLimiting(ApplicationConstants.Auth.RateLimitPolicy)]
        public async Task<IActionResult> ResetPassword([FromBody] HttpResetPasswordPostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: AllowAnonymous
            //*************************************************************
            string _methodName = "C:Auth:ResetPassword";
            try
            {
                IFunctionReturn _functionReturn = await _authFunctions.ResetPasswordAsync(_params, ClientIp, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    ClearRefreshCookie();
                    return Ok(_apiResponse.Success<object>(null, _functionReturn.Message[0]));
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>Change the signed-in sales user's password. Every session ends, so they sign in again.</summary>
        [HttpPost("change-password")]
        [Authorize]
        public async Task<IActionResult> ChangePassword([FromBody] HttpChangePasswordPostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Auth:ChangePassword";
            try
            {
                if (!TryGetUserId(out Guid _id)) return Unauthorized();
                IFunctionReturn _functionReturn = await _authFunctions.ChangePasswordAsync(_id, _params, ClientIp, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    ClearRefreshCookie();
                    return Ok(_apiResponse.Success<object>(null, _functionReturn.Message[0]));
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>The signed-in sales user (role, manager).</summary>
        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> Me(CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Auth:Me";
            try
            {
                if (!TryGetUserId(out Guid _id)) return Unauthorized();
                (CurrentSalesUserResponse _user, IFunctionReturn _functionReturn) = await _authFunctions.GetCurrentUserAsync(_id, _ct);
                return _functionReturn.Status ? Ok(_apiResponse.Success(_user)) : ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }
    }
}
