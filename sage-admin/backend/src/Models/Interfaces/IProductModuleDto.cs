using System.Collections.Generic;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.ProductModuleDto"/>.</summary>
    public interface IProductModuleDto
    {
        long Id { get; set; }
        long ProductId { get; set; }
        string Name { get; set; }
        int SortOrder { get; set; }
        bool IsActive { get; set; }
        bool HasLogo { get; set; }
        string LogoPath { get; set; }
        string LogoVersion { get; set; }
    }
}
