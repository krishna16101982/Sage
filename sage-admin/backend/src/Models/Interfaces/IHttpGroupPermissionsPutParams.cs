using System.Collections.Generic;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.HttpPost.HttpGroupPermissionsPutParams"/>.</summary>
    public interface IHttpGroupPermissionsPutParams
    {
        List<long> PermissionIds { get; set; }
    }
}
