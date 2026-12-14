using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;
using SageCommonLib.Models.Paging;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.Filter.GroupFilter"/>.</summary>
    public interface IGroupFilter
    {
        string Search { get; set; }
        string Status { get; set; }
    }
}
