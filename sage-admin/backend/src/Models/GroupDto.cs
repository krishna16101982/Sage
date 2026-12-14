using System;
using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>Permission group as listed. Id is the group's PublicId (internal ids are never exposed for groups).</summary>
    public class GroupDto : IGroupDto
    {
        public Guid Id { get; set; }
        /// <summary>Immutable once created.</summary>
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; }
        /// <summary>Active or Inactive. An inactive group grants nothing.</summary>
        public string Status { get; set; } = string.Empty;
        public bool IsSystem { get; set; }
        public int UserCount { get; set; }
        public int PermissionCount { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? UpdatedAtUtc { get; set; }
    }
}
