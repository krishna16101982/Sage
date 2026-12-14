using System.Collections.Generic;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.ModuleDto"/>.</summary>
    public interface IModuleDto
    {
        long Id { get; set; }
        string Code { get; set; }
        string Name { get; set; }
        string Category { get; set; }
        int SortOrder { get; set; }
        bool IsActive { get; set; }
        bool IsSystem { get; set; }
        int PermissionCount { get; set; }
        string MenuPath { get; set; }
        List<PermissionDto> Permissions { get; set; }
    }
}
