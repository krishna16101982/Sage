using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.HttpPost.HttpLoginPostParams"/>.</summary>
    public interface IHttpLoginPostParams
    {
        string Username { get; set; }
        string Password { get; set; }
    }
}
