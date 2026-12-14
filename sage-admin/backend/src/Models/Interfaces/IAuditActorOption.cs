using System.Collections.Generic;
using System.Text.Json;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;
using SageCommonLib.Models.Paging;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.AuditActorOption"/>.</summary>
    public interface IAuditActorOption
    {
        Guid Id { get; set; }
        string Name { get; set; }
    }
}
