using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.HttpPost.HttpResetPasswordPostParams"/>.</summary>
    public interface IHttpResetPasswordPostParams
    {
        string Token { get; set; }
        string NewPassword { get; set; }
        string ConfirmPassword { get; set; }
    }
}
