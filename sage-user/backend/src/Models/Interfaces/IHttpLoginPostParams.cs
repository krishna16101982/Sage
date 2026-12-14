using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.HttpPost.HttpLoginPostParams"/>.</summary>
    public interface IHttpLoginPostParams
    {
        string Username { get; set; }
        string Password { get; set; }
    }
}
