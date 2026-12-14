using System.Collections.Generic;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.HttpPost.HttpProductPutParams"/>.</summary>
    public interface IHttpProductPutParams
    {
        long CategoryId { get; set; }
        string Name { get; set; }
        string Description { get; set; }
        string UnitName { get; set; }
        int? SolutionAreaId { get; set; }
        int? DistributorId { get; set; }
        int SortOrder { get; set; }
        bool IsActive { get; set; }
    }
}
