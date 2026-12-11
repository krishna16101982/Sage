using System.Collections.Generic;

namespace SageAdminApi.Models.HttpPost
{
    public class HttpProductCategoryPostParams
    {
        /// <summary>Immutable once created.</summary>
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; }
        public int SortOrder { get; set; }
    }

    public class HttpProductCategoryPutParams
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class HttpProductPostParams
    {
        public long CategoryId { get; set; }
        /// <summary>Immutable once created.</summary>
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; }
        /// <summary>What it is counted in on the order form, singular (e.g. Employee); empty = Seat.</summary>
        public string UnitName { get; set; }
        /// <summary>Optional (Cyber Security): a 'SolutionArea' list value id.</summary>
        public int? SolutionAreaId { get; set; }
        /// <summary>Optional: a 'Distributor' list value id (the "Disti").</summary>
        public int? DistributorId { get; set; }
        public int SortOrder { get; set; }
    }

    public class HttpProductPutParams
    {
        /// <summary>The product may move to another active category.</summary>
        public long CategoryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; }
        /// <summary>What it is counted in on the order form, singular (e.g. Employee); empty = Seat.</summary>
        public string UnitName { get; set; }
        /// <summary>Optional (Cyber Security): a 'SolutionArea' list value id.</summary>
        public int? SolutionAreaId { get; set; }
        /// <summary>Optional: a 'Distributor' list value id (the "Disti").</summary>
        public int? DistributorId { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class HttpProductPlanPostParams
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

    public class HttpProductPlanPutParams : HttpProductPlanPostParams
    {
        public bool IsActive { get; set; } = true;
    }

    /// <summary>All seat ranges of a plan for one financial year. An empty list removes that year.</summary>
    public class HttpPlanSeatPricesPutParams
    {
        public List<HttpSeatPriceRange> Ranges { get; set; } = new List<HttpSeatPriceRange>();
    }

    public class HttpSeatPriceRange
    {
        public int? MinSeats { get; set; }
        /// <summary>Blank = "and above" (last range only).</summary>
        public int? MaxSeats { get; set; }
        /// <summary>Per seat, INR, at most 2 decimals.</summary>
        public decimal? Price { get; set; }
        /// <summary>Optional; blank = the plan's own cost.</summary>
        public decimal? Cost { get; set; }
    }

    /// <summary>POST / PUT a product's Module / Solution.</summary>
    public class HttpProductModuleParams
    {
        public string Name { get; set; } = string.Empty;
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }

    /// <summary>PUT a product's order form wording: section key -> text (empty = use the general text).</summary>
    public class HttpProductWordingParams
    {
        public Dictionary<string, string> Values { get; set; } = new Dictionary<string, string>();
    }

    /// <summary>PUT a logo: a PNG file as base64 (at most 1 MB).</summary>
    public class HttpLogoPutParams
    {
        public string Data { get; set; } = string.Empty;
    }
}
