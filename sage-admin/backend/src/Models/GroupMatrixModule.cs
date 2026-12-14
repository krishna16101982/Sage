using System;
using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    public class GroupMatrixModule : IGroupMatrixModule
    {
        public long Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; }
        public bool IsActive { get; set; }
        public List<GroupMatrixPermission> Permissions { get; set; } = new List<GroupMatrixPermission>();
    }
}
