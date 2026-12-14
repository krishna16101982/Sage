using System;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>My Profile: the signed-in admin's own account, with when the password was last changed and their recent activity.</summary>
    public class ProfileDto : AdminUserDto, IProfileDto
    {
        public DateTime PasswordUpdatedAtUtc { get; set; }
        /// <summary>The last changes this admin made (newest first), from the audit log.</summary>
        public System.Collections.Generic.List<ProfileActivity> RecentActivity { get; set; } = new System.Collections.Generic.List<ProfileActivity>();
    }
}
