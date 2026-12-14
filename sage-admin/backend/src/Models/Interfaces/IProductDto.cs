using System.Collections.Generic;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.ProductDto"/>.</summary>
    public interface IProductDto
    {
        long Id { get; set; }
        long CategoryId { get; set; }
        string Code { get; set; }
        string Name { get; set; }
        string Description { get; set; }
        int SortOrder { get; set; }
        bool IsActive { get; set; }
        string UnitName { get; set; }
        int? SolutionAreaId { get; set; }
        string SolutionAreaName { get; set; }
        int? DistributorId { get; set; }
        string DistributorName { get; set; }
        bool HasLogo { get; set; }
        string LogoPath { get; set; }
        string LogoVersion { get; set; }
        List<ProductPlanDto> Plans { get; set; }
        List<ProductModuleDto> Modules { get; set; }
    }
}
