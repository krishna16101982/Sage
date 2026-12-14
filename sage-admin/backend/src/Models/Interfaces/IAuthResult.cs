using System.Collections.Generic;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.AuthResult"/>.</summary>
    public interface IAuthResult
    {
        LoginResponse Response { get; set; }
        string RefreshToken { get; set; }
        DateTime RefreshTokenExpiresAtUtc { get; set; }
    }
}
