using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.HttpPost.HttpForgotPasswordPostParams"/>.</summary>
    public interface IHttpForgotPasswordPostParams
    {
        string Email { get; set; }
    }
}
