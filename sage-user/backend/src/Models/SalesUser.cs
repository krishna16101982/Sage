using System;
using SageCommonLib.Globals;
using SageUserApi.Globals;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>Row model for dbo.SalesUsers (sign-in columns).</summary>
    public class SalesUser : ISalesUser
    {
        public long Id { get; set; }
        public Guid PublicId { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public bool MustChangePassword { get; set; }
        public string Role { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime? LockoutEndUtc { get; set; }
        public int PermissionVersion { get; set; }
        public string ManagerName { get; set; }
        public bool CanRequestCancellation { get; set; }
    }
}
