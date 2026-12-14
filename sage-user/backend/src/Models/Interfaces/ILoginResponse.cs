using System;
using SageCommonLib.Globals;
using SageUserApi.Globals;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.LoginResponse"/>.</summary>
    public interface ILoginResponse
    {
        string AccessToken { get; set; }
        int ExpiresIn { get; set; }
        CurrentSalesUserResponse User { get; set; }
    }
}
