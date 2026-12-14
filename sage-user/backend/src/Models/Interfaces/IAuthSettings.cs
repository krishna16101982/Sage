using System;
using SageCommonLib.Globals;
using SageUserApi.Globals;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.AuthSettings"/>.</summary>
    public interface IAuthSettings
    {
        int MaxFailedLoginAttempts { get; set; }
        int LockoutMinutes { get; set; }
        int PasswordHashIterations { get; set; }
        bool RefreshCookieSecure { get; set; }
        string RefreshCookieSameSite { get; set; }
        int PasswordResetMinutes { get; set; }
        string FrontendBaseUrl { get; set; }
        string LoginSource { get; set; }
        int LoginSourceCacheSeconds { get; set; }
    }
}
