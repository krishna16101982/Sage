using System;
using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>Body of login and refresh responses. The refresh token is NOT in the body; it is an HttpOnly cookie.</summary>
    public class LoginResponse : ILoginResponse
    {
        public string AccessToken { get; set; } = string.Empty;
        public int ExpiresIn { get; set; }
        public CurrentUserResponse User { get; set; } = new CurrentUserResponse();
    }
}
