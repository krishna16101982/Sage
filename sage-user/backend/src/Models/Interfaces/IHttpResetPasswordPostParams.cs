using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.HttpPost.HttpResetPasswordPostParams"/>.</summary>
    public interface IHttpResetPasswordPostParams
    {
        string Token { get; set; }
        string NewPassword { get; set; }
        string ConfirmPassword { get; set; }
    }
}
