using SageUserApi.Models.Interfaces;
namespace SageUserApi.Models.HttpPost
{
    public class HttpForgotPasswordPostParams : IHttpForgotPasswordPostParams
    {
        public string Email { get; set; } = string.Empty;
    }
}
