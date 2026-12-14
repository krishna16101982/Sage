using System;
using SageCommonLib.Globals;
using SageUserApi.Globals;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.AuthResult"/>.</summary>
    public interface IAuthResult
    {
        LoginResponse Response { get; set; }
        string RefreshToken { get; set; }
        DateTime RefreshTokenExpiresAtUtc { get; set; }
    }
}
