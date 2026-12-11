using System.Collections.Generic;

namespace SageAdminApi.Models
{
    /// <summary>GET api/admin/products/options: the product form's drop-downs.</summary>
    public class ProductOptions
    {
        public List<ProductListOption> SolutionAreas { get; set; } = new List<ProductListOption>();
        public List<ProductListOption> Distributors { get; set; } = new List<ProductListOption>();
    }

    public class ProductListOption
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }

    public class ProductCategoryDto
    {
        public long Id { get; set; }
        /// <summary>Immutable once created.</summary>
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; }
        public List<ProductDto> Products { get; set; } = new List<ProductDto>();
    }

    public class ProductDto
    {
        public long Id { get; set; }
        public long CategoryId { get; set; }
        /// <summary>Immutable once created.</summary>
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; }
        /// <summary>What it is counted in on the order form, singular (e.g. Employee); null = Seat (DDL 042).</summary>
        public string UnitName { get; set; }
        /// <summary>Cyber Security: the solution area (MasterValues 'SolutionArea', DDL 054); null = none.</summary>
        public int? SolutionAreaId { get; set; }
        public string SolutionAreaName { get; set; }
        /// <summary>The distributor ("Disti", MasterValues 'Distributor', DDL 054); null = none.</summary>
        public int? DistributorId { get; set; }
        public string DistributorName { get; set; }
        /// <summary>A logo is uploaded (printed on the order form PDF / Word).</summary>
        public bool HasLogo { get; set; }
        /// <summary>The logo file, relative to the logo folder (OrderFormPdf:LogoPath), e.g. product-12.png (DDL 044).</summary>
        public string LogoPath { get; set; }
        /// <summary>Changes when the logo changes (for the screen to load the new one).</summary>
        public string LogoVersion { get; set; }
        public List<ProductPlanDto> Plans { get; set; } = new List<ProductPlanDto>();
        /// <summary>Module / Solutions (DDL 037): chosen and shown on orders; the plans are the product's.</summary>
        public List<ProductModuleDto> Modules { get; set; } = new List<ProductModuleDto>();
    }

    /// <summary>A Module / Solution of a product, e.g. Freshworks "IT Service". Only chosen and shown on orders.</summary>
    public class ProductModuleDto
    {
        public long Id { get; set; }
        public long ProductId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int SortOrder { get; set; }
        public bool IsActive { get; set; }
        /// <summary>Its own logo (else the product's is printed).</summary>
        public bool HasLogo { get; set; }
        /// <summary>The logo file, relative to the logo folder, e.g. module-5.png.</summary>
        public string LogoPath { get; set; }
        public string LogoVersion { get; set; }
    }

    /// <summary>One section of a product's standard order form wording (DDL 041).</summary>
    public class ProductWordingSection
    {
        /// <summary>signReturnLine, signReturnInstruction, orderNotes, freeMonthNote, taxInformation, signatureClauses or footer.</summary>
        public string Key { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        /// <summary>The product's own text; null = the general text is used.</summary>
        public string Value { get; set; }
        /// <summary>The general text (Settings > OrderForm.*), shown for comparison.</summary>
        public string Standard { get; set; }
    }

    /// <summary>A product's or module's logo: PNG as base64, and where the file is kept.</summary>
    public class ProductLogoDto
    {
        public string Data { get; set; } = string.Empty;
        /// <summary>The file, relative to the logo folder (null for a logo uploaded before DDL 044, kept in the database).</summary>
        public string Path { get; set; }
    }

    /// <summary>A price-list entry. Price and Cost are per unit (INR) for one term of DurationCount x DurationUnit.</summary>
    public class ProductPlanDto
    {
        public long Id { get; set; }
        public long ProductId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; }
        /// <summary>Month, Quarter or Year.</summary>
        public string DurationUnit { get; set; } = string.Empty;
        public int DurationCount { get; set; }
        public decimal Price { get; set; }
        public decimal Cost { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; }
        /// <summary>Optional item that comes with the plan, printed on the order form.</summary>
        public string IncludedItemTitle { get; set; }
        /// <summary>May use {paidMonths}, {freeMonths}, {totalMonths} and {seats}.</summary>
        public string IncludedItemDescription { get; set; }
        /// <summary>Standard quantity of the included item on an order (e.g. 1000).</summary>
        public int? IncludedItemQuantity { get; set; }
        /// <summary>Base + extra price (DDL 038): Price covers this many units (e.g. 50 employees); null = a normal per-unit price.</summary>
        public int? IncludedUnits { get; set; }
        /// <summary>Price of each unit above IncludedUnits, for one plan term (e.g. 85).</summary>
        public decimal? ExtraUnitPrice { get; set; }
        /// <summary>Cost of each unit above IncludedUnits (Cost is then the cost of the base block).</summary>
        public decimal? ExtraUnitCost { get; set; }
        /// <summary>How the plan is priced (DDL 040): Fixed, SeatRanges, Open (entered on the order form) or BasePlusExtra.</summary>
        public string PriceType { get; set; } = "Fixed";
        /// <summary>True when the plan is priced by seat range (dbo.ProductPlanSeatPrices); Price/Cost are then only a fallback.</summary>
        public bool HasSeatPrices { get; set; }
    }

    /// <summary>One seat range of a plan for one financial year. Price and Cost are per seat for one plan term.</summary>
    public class SeatPriceRange
    {
        public int MinSeats { get; set; }
        /// <summary>Null = "and above".</summary>
        public int? MaxSeats { get; set; }
        public decimal Price { get; set; }
        /// <summary>Null = the plan's own cost.</summary>
        public decimal? Cost { get; set; }
    }

    /// <summary>A plan's seat ranges for one Indian financial year (2027 = FY27 = Apr 2026 to Mar 2027).</summary>
    public class PlanSeatPriceYear
    {
        public int FiscalYear { get; set; }
        public List<SeatPriceRange> Ranges { get; set; } = new List<SeatPriceRange>();
    }
}
