using SageAdminApi.Models.Interfaces;
namespace SageAdminApi.Models.HttpPost
{
    public class HttpResetPasswordPostParams : IHttpResetPasswordPostParams
    {
        public string Token { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
