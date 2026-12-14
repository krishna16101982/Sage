using System;
using System.Collections.Generic;
using System.Text.Json;
using SageCommonLib.Models.Paging;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models.Filter
{
    /// <summary>Query string of GET api/admin/audit-logs (sortDirection asc|desc; newest first by default).</summary>
    public class AuditLogFilter : HttpPaging, IAuditLogFilter
    {
        public string Search { get; set; }
        public string EntityType { get; set; }
        public string Action { get; set; }
        /// <summary>admin, sales or system.</summary>
        public string ActorType { get; set; }
        /// <summary>One admin user's actions.</summary>
        public Guid? ActorId { get; set; }
        public DateOnly? From { get; set; }
        public DateOnly? To { get; set; }
    }
}
