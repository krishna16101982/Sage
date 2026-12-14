using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models.HttpPost
{
    public class HttpProductPlanPostParams : IHttpProductPlanPostParams
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; }
        /// <summary>Month, Quarter or Year.</summary>
        public string DurationUnit { get; set; } = "Year";
        public int DurationCount { get; set; } = 1;
        /// <summary>Required. Per unit, INR, at most 2 decimals.</summary>
        public decimal? Price { get; set; }
        /// <summary>Required. Per unit, INR, at most 2 decimals.</summary>
        public decimal? Cost { get; set; }
        public int SortOrder { get; set; }
        /// <summary>Optional item that comes with the plan, printed on the order form (e.g. LinkedIn "Sales Navigator Team Link Extend Seat").</summary>
        public string IncludedItemTitle { get; set; }
        /// <summary>May use {paidMonths}, {freeMonths}, {totalMonths} and {seats}.</summary>
        public string IncludedItemDescription { get; set; }
        /// <summary>Standard quantity of the included item on an order (e.g. 1000 Team Link Extend seats).</summary>
        public int? IncludedItemQuantity { get; set; }
        /// <summary>Base + extra price (DDL 038): Price covers this many units (e.g. 50 employees); null = a normal per-unit price.</summary>
        public int? IncludedUnits { get; set; }
        /// <summary>Price of each unit above IncludedUnits, for one plan term (e.g. 85).</summary>
        public decimal? ExtraUnitPrice { get; set; }
        /// <summary>Cost of each unit above IncludedUnits (Cost is then the cost of the base block).</summary>
        public decimal? ExtraUnitCost { get; set; }
        /// <summary>How the plan is priced (DDL 040): Fixed, SeatRanges, Open (entered on the order form) or BasePlusExtra.</summary>
        public string PriceType { get; set; }   // null = worked out from the values
    }
}
