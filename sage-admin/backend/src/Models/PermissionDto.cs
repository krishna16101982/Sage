using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    public class PermissionDto : IPermissionDto
    {
        public long Id { get; set; }
        public long ModuleId { get; set; }
        public string ModuleCode { get; set; } = string.Empty;
        public string ModuleName { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        /// <summary>Module.Action, e.g. Employee.View. Derived; never edited.</summary>
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; }
        public bool IsActive { get; set; }
        public bool IsSystem { get; set; }
    }
}
