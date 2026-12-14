using System.Collections.Generic;
using System.Text.Json;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;
using SageCommonLib.Models.Paging;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.Filter.AuditLogFilter"/>.</summary>
    public interface IAuditLogFilter
    {
        string Search { get; set; }
        string EntityType { get; set; }
        string Action { get; set; }
        string ActorType { get; set; }
        Guid? ActorId { get; set; }
        DateOnly? From { get; set; }
        DateOnly? To { get; set; }
    }
}
