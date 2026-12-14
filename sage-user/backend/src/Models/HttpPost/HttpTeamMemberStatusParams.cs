using SageUserApi.Models.Interfaces;
namespace SageUserApi.Models.HttpPost
{
    /// <summary>Body of PUT api/user/sales/team-members/{id}/status: "Active" or "Inactive".</summary>
    public class HttpTeamMemberStatusParams : IHttpTeamMemberStatusParams
    {
        public string Status { get; set; } = string.Empty;
    }
}
