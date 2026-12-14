using System.Collections.Generic;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.HttpPost.HttpProductModuleParams"/>.</summary>
    public interface IHttpProductModuleParams
    {
        string Name { get; set; }
        int SortOrder { get; set; }
        bool IsActive { get; set; }
    }
}
