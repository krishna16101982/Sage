using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.HttpPost.HttpPermissionPostParams"/>.</summary>
    public interface IHttpPermissionPostParams
    {
        long ModuleId { get; set; }
        string Action { get; set; }
        string Name { get; set; }
        string Description { get; set; }
    }
}
