using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    public class ModuleDto : IModuleDto
    {
        public long Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; }
        public bool IsSystem { get; set; }
        public int PermissionCount { get; set; }
        /// <summary>Sidebar link (e.g. /products); null = not in the sidebar.</summary>
        public string MenuPath { get; set; }
        /// <summary>Filled by GET permissions/modules (used by the group permission matrix).</summary>
        public List<PermissionDto> Permissions { get; set; } = new List<PermissionDto>();
    }
}
