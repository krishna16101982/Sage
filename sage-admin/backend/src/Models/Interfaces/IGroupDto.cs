using System.Collections.Generic;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.GroupDto"/>.</summary>
    public interface IGroupDto
    {
        Guid Id { get; set; }
        string Code { get; set; }
        string Name { get; set; }
        string Description { get; set; }
        string Status { get; set; }
        bool IsSystem { get; set; }
        int UserCount { get; set; }
        int PermissionCount { get; set; }
        DateTime CreatedAtUtc { get; set; }
        DateTime? UpdatedAtUtc { get; set; }
    }
}
