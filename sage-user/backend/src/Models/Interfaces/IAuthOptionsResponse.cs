using System;
using SageCommonLib.Globals;
using SageUserApi.Globals;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.AuthOptionsResponse"/>.</summary>
    public interface IAuthOptionsResponse
    {
        string LoginSource { get; set; }
        bool CanChangePassword { get; set; }
    }
}
