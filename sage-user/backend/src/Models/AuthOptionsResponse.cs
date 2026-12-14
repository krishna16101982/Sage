using System;
using SageCommonLib.Globals;
using SageUserApi.Globals;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>GET api/user/auth/options: what the sign-in page should show (no secrets).</summary>
    public class AuthOptionsResponse : IAuthOptionsResponse
    {
        /// <summary>"Database" or "CompanyApi".</summary>
        public string LoginSource { get; set; } = string.Empty;
        /// <summary>False with CompanyApi: no change / forgot password in Sage.</summary>
        public bool CanChangePassword { get; set; }
    }
}
