using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;
using SageCommonLib.Models.Paging;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.Filter.PermissionFilter"/>.</summary>
    public interface IPermissionFilter
    {
        long? ModuleId { get; set; }
        string Search { get; set; }
        bool? IsActive { get; set; }
    }
}
