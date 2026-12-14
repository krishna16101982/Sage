using System;
using SageCommonLib.Globals;
using SageUserApi.Globals;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>Bound from the "AuthSettings" configuration section.</summary>
    public class AuthSettings : IAuthSettings
    {
        public const string SectionName = "AuthSettings";
        public int MaxFailedLoginAttempts { get; set; } = 5;
        public int LockoutMinutes { get; set; } = 15;
        /// <summary>PBKDF2 iterations for new hashes (tests lower this for speed; keep the default elsewhere).</summary>
        public int PasswordHashIterations { get; set; } = Constants.Password.Pbkdf2Iterations;
        public bool RefreshCookieSecure { get; set; } = true;
        public string RefreshCookieSameSite { get; set; } = "Lax";
        /// <summary>How long an emailed "forgot password" link works.</summary>
        public int PasswordResetMinutes { get; set; } = 30;
        /// <summary>The User Panel's address, used to build the reset link.</summary>
        public string FrontendBaseUrl { get; set; } = "http://localhost:4300";
        /// <summary>
        /// Leave empty: the Admin Panel setting "User Panel sign-in" (Auth.LoginSource) decides, and can be changed any time.
        /// Set it ("Database" or "CompanyApi") only to force one source on this server; it then wins over the Admin Panel.
        /// With CompanyApi the person signs in with their i2k2 email and password, must also be an active Sage sales user with
        /// that email, and change / forgot password are turned off (they are done in i2k2).
        /// </summary>
        public string LoginSource { get; set; } = string.Empty;
        /// <summary>How long the Admin Panel setting is kept before it is read again (seconds; 0 = every time).</summary>
        public int LoginSourceCacheSeconds { get; set; } = 30;
    }
}
