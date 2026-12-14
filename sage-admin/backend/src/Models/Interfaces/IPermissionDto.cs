using System.Collections.Generic;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.PermissionDto"/>.</summary>
    public interface IPermissionDto
    {
        long Id { get; set; }
        long ModuleId { get; set; }
        string ModuleCode { get; set; }
        string ModuleName { get; set; }
        string Action { get; set; }
        string Code { get; set; }
        string Name { get; set; }
        string Description { get; set; }
        bool IsActive { get; set; }
        bool IsSystem { get; set; }
    }
}
