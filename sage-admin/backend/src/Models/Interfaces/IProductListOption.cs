using System.Collections.Generic;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.ProductListOption"/>.</summary>
    public interface IProductListOption
    {
        int Id { get; set; }
        string Name { get; set; }
        bool IsActive { get; set; }
    }
}
