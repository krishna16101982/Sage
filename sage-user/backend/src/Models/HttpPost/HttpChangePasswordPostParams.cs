using SageUserApi.Models.Interfaces;
namespace SageUserApi.Models.HttpPost
{
    public class HttpChangePasswordPostParams : IHttpChangePasswordPostParams
    {
        public string CurrentPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
