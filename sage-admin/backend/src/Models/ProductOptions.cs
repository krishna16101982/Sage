using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>GET api/admin/products/options: the product form's drop-downs.</summary>
    public class ProductOptions : IProductOptions
    {
        public List<ProductListOption> SolutionAreas { get; set; } = new List<ProductListOption>();
        public List<ProductListOption> Distributors { get; set; } = new List<ProductListOption>();
    }
}
