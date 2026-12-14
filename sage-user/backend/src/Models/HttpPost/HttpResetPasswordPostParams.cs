using SageUserApi.Models.Interfaces;
namespace SageUserApi.Models.HttpPost
{
    /// <summary>From the emailed link: the token, and the new password twice.</summary>
    public class HttpResetPasswordPostParams : IHttpResetPasswordPostParams
    {
        public string Token { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
