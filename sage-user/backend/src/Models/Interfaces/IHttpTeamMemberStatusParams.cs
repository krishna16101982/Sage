using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.HttpPost.HttpTeamMemberStatusParams"/>.</summary>
    public interface IHttpTeamMemberStatusParams
    {
        string Status { get; set; }
    }
}
