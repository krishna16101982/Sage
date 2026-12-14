using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models.HttpPost
{
    /// <summary>The complete permission set the group should hold afterwards (replaces the current set).</summary>
    public class HttpGroupPermissionsPutParams : IHttpGroupPermissionsPutParams
    {
        public List<long> PermissionIds { get; set; } = new List<long>();
    }
}
