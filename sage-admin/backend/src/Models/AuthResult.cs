using System;
using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>Internal result of login/refresh: the controller turns RefreshToken into a cookie.</summary>
    public class AuthResult : IAuthResult
    {
        public LoginResponse Response { get; set; } = new LoginResponse();
        public string RefreshToken { get; set; } = string.Empty;
        public DateTime RefreshTokenExpiresAtUtc { get; set; }
    }
}
