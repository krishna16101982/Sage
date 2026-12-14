using System.Collections.Generic;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.ProductCategoryDto"/>.</summary>
    public interface IProductCategoryDto
    {
        long Id { get; set; }
        string Code { get; set; }
        string Name { get; set; }
        string Description { get; set; }
        int SortOrder { get; set; }
        bool IsActive { get; set; }
        List<ProductDto> Products { get; set; }
    }
}
