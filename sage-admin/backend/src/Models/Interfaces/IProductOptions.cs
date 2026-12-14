using System.Collections.Generic;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.ProductOptions"/>.</summary>
    public interface IProductOptions
    {
        List<ProductListOption> SolutionAreas { get; set; }
        List<ProductListOption> Distributors { get; set; }
    }
}
