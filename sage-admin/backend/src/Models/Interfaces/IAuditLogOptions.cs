using System.Collections.Generic;
using System.Text.Json;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;
using SageCommonLib.Models.Paging;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.AuditLogOptions"/>.</summary>
    public interface IAuditLogOptions
    {
        List<string> EntityTypes { get; set; }
        List<string> Actions { get; set; }
        List<AuditActorOption> Admins { get; set; }
    }
}
