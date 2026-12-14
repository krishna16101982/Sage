using SageAdminApi.Models.Interfaces;
namespace SageAdminApi.Models.HttpPost
{
    public class HttpLoginPostParams : IHttpLoginPostParams
    {
        /// <summary>Username or email.</summary>
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}
