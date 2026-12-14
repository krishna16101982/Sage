using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.HttpPost.HttpModulePutParams"/>.</summary>
    public interface IHttpModulePutParams
    {
        string Name { get; set; }
        string Category { get; set; }
        int SortOrder { get; set; }
        bool IsActive { get; set; }
        string MenuPath { get; set; }
    }
}
