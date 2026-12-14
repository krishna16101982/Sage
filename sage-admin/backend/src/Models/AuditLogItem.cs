using System;
using System.Collections.Generic;
using System.Text.Json;
using SageCommonLib.Models.Paging;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>One row of the audit log list.</summary>
    public class AuditLogItem : IAuditLogItem
    {
        public long Id { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        /// <summary>admin (Admin Panel user), sales (User Panel user) or system (no signed-in user, e.g. a failed sign-in).</summary>
        public string ActorType { get; set; } = string.Empty;
        public string ActorName { get; set; }
        public string ActorUsername { get; set; }
        public string Action { get; set; } = string.Empty;
        public string EntityType { get; set; } = string.Empty;
        public string EntityId { get; set; }
        public string IpAddress { get; set; }
        public bool HasOldValues { get; set; }
        public bool HasNewValues { get; set; }
    }
}
