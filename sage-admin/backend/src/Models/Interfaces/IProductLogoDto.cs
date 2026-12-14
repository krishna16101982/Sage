using System.Collections.Generic;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.ProductLogoDto"/>.</summary>
    public interface IProductLogoDto
    {
        string Data { get; set; }
        string Path { get; set; }
    }
}
