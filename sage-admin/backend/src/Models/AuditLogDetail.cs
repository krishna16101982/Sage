using System;
using System.Collections.Generic;
using System.Text.Json;
using SageCommonLib.Models.Paging;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>One audit entry with the values before and after the change (JSON objects as recorded).</summary>
    public class AuditLogDetail : AuditLogItem, IAuditLogDetail
    {
        public JsonElement? OldValues { get; set; }
        public JsonElement? NewValues { get; set; }
    }
}
