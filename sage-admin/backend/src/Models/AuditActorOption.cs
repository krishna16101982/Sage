using System;
using System.Collections.Generic;
using System.Text.Json;
using SageCommonLib.Models.Paging;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    public class AuditActorOption : IAuditActorOption
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}
