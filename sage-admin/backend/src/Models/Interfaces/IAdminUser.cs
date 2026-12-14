using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.AdminUser"/>.</summary>
    public interface IAdminUser
    {
        long Id { get; set; }
        Guid PublicId { get; set; }
        string FirstName { get; set; }
        string LastName { get; set; }
        string Username { get; set; }
        string Email { get; set; }
        string PasswordHash { get; set; }
        bool MustChangePassword { get; set; }
        bool IsSuperAdmin { get; set; }
        string Status { get; set; }
        int FailedLoginCount { get; set; }
        DateTime? LockoutEndUtc { get; set; }
        int PermissionVersion { get; set; }
    }
}
