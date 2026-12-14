using System;
using SageCommonLib.Globals;
using SageUserApi.Globals;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.SalesUser"/>.</summary>
    public interface ISalesUser
    {
        long Id { get; set; }
        Guid PublicId { get; set; }
        string FirstName { get; set; }
        string LastName { get; set; }
        string Username { get; set; }
        string Email { get; set; }
        string PasswordHash { get; set; }
        bool MustChangePassword { get; set; }
        string Role { get; set; }
        string Status { get; set; }
        DateTime? LockoutEndUtc { get; set; }
        int PermissionVersion { get; set; }
        string ManagerName { get; set; }
        bool CanRequestCancellation { get; set; }
    }
}
