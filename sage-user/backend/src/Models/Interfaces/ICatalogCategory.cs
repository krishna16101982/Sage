using System.Collections.Generic;
using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.CatalogCategory"/>.</summary>
    public interface ICatalogCategory
    {
        long Id { get; set; }
        string Code { get; set; }
        string Name { get; set; }
        List<CatalogProduct> Products { get; set; }
    }
}
