using System.Collections.Generic;
using System.Text.Json;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;
using SageCommonLib.Models.Paging;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.AuditLogItem"/>.</summary>
    public interface IAuditLogItem
    {
        long Id { get; set; }
        DateTime CreatedAtUtc { get; set; }
        string ActorType { get; set; }
        string ActorName { get; set; }
        string ActorUsername { get; set; }
        string Action { get; set; }
        string EntityType { get; set; }
        string EntityId { get; set; }
        string IpAddress { get; set; }
        bool HasOldValues { get; set; }
        bool HasNewValues { get; set; }
    }
}
