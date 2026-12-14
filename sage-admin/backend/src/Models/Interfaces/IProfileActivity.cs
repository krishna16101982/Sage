using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.ProfileActivity"/>.</summary>
    public interface IProfileActivity
    {
        long Id { get; set; }
        string Action { get; set; }
        string EntityType { get; set; }
        string EntityId { get; set; }
        DateTime CreatedAtUtc { get; set; }
    }
}
