using System.Collections.Generic;
using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.CatalogPlan"/>.</summary>
    public interface ICatalogPlan
    {
        long Id { get; set; }
        string Name { get; set; }
        string Description { get; set; }
        string DurationUnit { get; set; }
        int DurationCount { get; set; }
        string IncludedItemTitle { get; set; }
        string IncludedItemDescription { get; set; }
        int? IncludedItemQuantity { get; set; }
        decimal Price { get; set; }
        decimal Cost { get; set; }
        int? IncludedUnits { get; set; }
        decimal? ExtraUnitPrice { get; set; }
        string PriceType { get; set; }
        bool HasSeatPrices { get; set; }
        int? PriceFiscalYear { get; set; }
        List<CatalogSeatPrice> SeatPrices { get; set; }
    }
}
