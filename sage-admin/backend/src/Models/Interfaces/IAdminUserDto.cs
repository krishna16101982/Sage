using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.AdminUserDto"/>.</summary>
    public interface IAdminUserDto
    {
        Guid Id { get; set; }
        string FirstName { get; set; }
        string LastName { get; set; }
        string Username { get; set; }
        string Email { get; set; }
        string MobileNumber { get; set; }
        string Status { get; set; }
        bool IsSuperAdmin { get; set; }
        Guid? GroupId { get; set; }
        string GroupName { get; set; }
        bool GroupIsActive { get; set; }
        bool MustChangePassword { get; set; }
        bool IsLockedOut { get; set; }
        DateTime? LastLoginAtUtc { get; set; }
        DateTime CreatedAtUtc { get; set; }
    }
}
