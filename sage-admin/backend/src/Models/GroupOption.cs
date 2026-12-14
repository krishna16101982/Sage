using System;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>An active permission group, for the group drop-down.</summary>
    public class GroupOption : IGroupOption
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
    }
}
