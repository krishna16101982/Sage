using System.Collections.Generic;
using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.CatalogProduct"/>.</summary>
    public interface ICatalogProduct
    {
        long Id { get; set; }
        string Code { get; set; }
        string Name { get; set; }
        string Description { get; set; }
        List<CatalogPlan> Plans { get; set; }
        List<CatalogModule> Modules { get; set; }
        string UnitName { get; set; }
        string SolutionArea { get; set; }
        string Distributor { get; set; }
        OrderWording Wording { get; set; }
    }
}
