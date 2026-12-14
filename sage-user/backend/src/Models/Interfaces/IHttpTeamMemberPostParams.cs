using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.HttpPost.HttpTeamMemberPostParams"/>.</summary>
    public interface IHttpTeamMemberPostParams
    {
        string FirstName { get; set; }
        string LastName { get; set; }
        string Username { get; set; }
        string Email { get; set; }
        string MobileNumber { get; set; }
        string Password { get; set; }
        string ConfirmPassword { get; set; }
    }
}
