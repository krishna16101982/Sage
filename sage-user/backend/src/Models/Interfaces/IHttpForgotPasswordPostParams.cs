using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.HttpPost.HttpForgotPasswordPostParams"/>.</summary>
    public interface IHttpForgotPasswordPostParams
    {
        string Email { get; set; }
    }
}
