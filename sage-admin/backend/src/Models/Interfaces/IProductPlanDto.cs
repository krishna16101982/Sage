using System.Collections.Generic;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.ProductPlanDto"/>.</summary>
    public interface IProductPlanDto
    {
        long Id { get; set; }
        long ProductId { get; set; }
        string Name { get; set; }
        string Description { get; set; }
        string DurationUnit { get; set; }
        int DurationCount { get; set; }
        decimal Price { get; set; }
        decimal Cost { get; set; }
        int SortOrder { get; set; }
        bool IsActive { get; set; }
        string IncludedItemTitle { get; set; }
        string IncludedItemDescription { get; set; }
        int? IncludedItemQuantity { get; set; }
        int? IncludedUnits { get; set; }
        decimal? ExtraUnitPrice { get; set; }
        decimal? ExtraUnitCost { get; set; }
        string PriceType { get; set; }
        bool HasSeatPrices { get; set; }
    }
}
