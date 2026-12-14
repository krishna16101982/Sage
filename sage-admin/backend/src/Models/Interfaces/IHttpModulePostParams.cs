using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.HttpPost.HttpModulePostParams"/>.</summary>
    public interface IHttpModulePostParams
    {
        string Code { get; set; }
        string Name { get; set; }
        string Category { get; set; }
        int SortOrder { get; set; }
        string MenuPath { get; set; }
    }
}
