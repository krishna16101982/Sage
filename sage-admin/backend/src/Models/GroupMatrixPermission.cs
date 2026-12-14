using System;
using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    public class GroupMatrixPermission : IGroupMatrixPermission
    {
        public long Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; }
        /// <summary>False when the permission or its module is inactive (it can be kept or removed, not newly granted).</summary>
        public bool IsActive { get; set; }
        public bool Assigned { get; set; }
    }
}
