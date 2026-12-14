using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.HttpPost.HttpPermissionPutParams"/>.</summary>
    public interface IHttpPermissionPutParams
    {
        string Name { get; set; }
        string Description { get; set; }
        bool IsActive { get; set; }
    }
}
