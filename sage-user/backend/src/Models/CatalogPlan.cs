using System;
using System.Collections.Generic;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    public class CatalogPlan : ICatalogPlan
    {
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; }
        public string DurationUnit { get; set; } = string.Empty;
        public int DurationCount { get; set; }
        /// <summary>Optional item that comes with the plan, printed on the order form (e.g. "Sales Navigator Team Link Extend Seat").</summary>
        public string IncludedItemTitle { get; set; }
        /// <summary>May use {paidMonths}, {freeMonths}, {totalMonths} and {seats} (the order form fills them in).</summary>
        public string IncludedItemDescription { get; set; }
        /// <summary>Standard quantity of the included item (e.g. 1000).</summary>
        public int? IncludedItemQuantity { get; set; }
        /// <summary>List price per unit (INR) for one plan term.</summary>
        public decimal Price { get; set; }
        /// <summary>Cost per unit (INR) for one plan term.</summary>
        public decimal Cost { get; set; }
        /// <summary>Base + extra price (DDL 038): Price covers this many units; each unit above costs ExtraUnitPrice. Null = per unit.</summary>
        public int? IncludedUnits { get; set; }
        public decimal? ExtraUnitPrice { get; set; }
        /// <summary>Fixed, SeatRanges, Open (the seller enters the price) or BasePlusExtra (DDL 040).</summary>
        public string PriceType { get; set; } = "Fixed";
        /// <summary>True when the plan is priced by seat range (even if the current financial year has no prices yet).</summary>
        public bool HasSeatPrices { get; set; }
        /// <summary>The financial year SeatPrices are for (the current one: 2027 = FY27 = Apr 2026 to Mar 2027).</summary>
        public int? PriceFiscalYear { get; set; }
        /// <summary>This financial year's seat ranges: every seat of an order costs the price of the range its seat count falls in.</summary>
        public List<CatalogSeatPrice> SeatPrices { get; set; } = new List<CatalogSeatPrice>();
    }
}
