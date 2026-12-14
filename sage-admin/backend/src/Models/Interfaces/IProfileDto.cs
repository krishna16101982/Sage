using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.ProfileDto"/>.</summary>
    public interface IProfileDto : IAdminUserDto
    {
        DateTime PasswordUpdatedAtUtc { get; set; }
        System.Collections.Generic.List<ProfileActivity> RecentActivity { get; set; }
    }
}
