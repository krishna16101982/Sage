using SageAdminApi.Models.Interfaces;
namespace SageAdminApi.Models.HttpPost
{
    public class HttpForgotPasswordPostParams : IHttpForgotPasswordPostParams
    {
        public string Email { get; set; } = string.Empty;
    }
}
