using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;
using SageCommonLib.Globals;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.AuthSettings"/>.</summary>
    public interface IAuthSettings
    {
        int MaxFailedLoginAttempts { get; set; }
        int LockoutMinutes { get; set; }
        int PasswordResetMinutes { get; set; }
        int PasswordHashIterations { get; set; }
        bool RefreshCookieSecure { get; set; }
        string RefreshCookieSameSite { get; set; }
        string FrontendBaseUrl { get; set; }
    }
}
