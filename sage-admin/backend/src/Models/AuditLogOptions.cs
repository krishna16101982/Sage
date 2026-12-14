using System;
using System.Collections.Generic;
using System.Text.Json;
using SageCommonLib.Models.Paging;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>Values for the audit log filters.</summary>
    public class AuditLogOptions : IAuditLogOptions
    {
        public List<string> EntityTypes { get; set; } = new List<string>();
        public List<string> Actions { get; set; } = new List<string>();
        /// <summary>Admin users who appear in the log.</summary>
        public List<AuditActorOption> Admins { get; set; } = new List<AuditActorOption>();
    }
}
