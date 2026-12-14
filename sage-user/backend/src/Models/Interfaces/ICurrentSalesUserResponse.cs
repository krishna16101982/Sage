using System;
using SageCommonLib.Globals;
using SageUserApi.Globals;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.CurrentSalesUserResponse"/>.</summary>
    public interface ICurrentSalesUserResponse
    {
        Guid Id { get; set; }
        string Username { get; set; }
        string Email { get; set; }
        string FirstName { get; set; }
        string LastName { get; set; }
        string Role { get; set; }
        bool IsManager { get; set; }
        string ManagerName { get; set; }
        bool MustChangePassword { get; set; }
        bool CanRequestCancellation { get; set; }
    }
}
