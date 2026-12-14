using System.Collections.Generic;
using System.Text.Json;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;
using SageCommonLib.Models.Paging;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.AuditLogDetail"/>.</summary>
    public interface IAuditLogDetail : IAuditLogItem
    {
        JsonElement? OldValues { get; set; }
        JsonElement? NewValues { get; set; }
    }
}
