using System.Collections.Generic;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.LoginResponse"/>.</summary>
    public interface ILoginResponse
    {
        string AccessToken { get; set; }
        int ExpiresIn { get; set; }
        CurrentUserResponse User { get; set; }
    }
}
