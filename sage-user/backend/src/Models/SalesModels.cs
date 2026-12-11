using System;
using System.Collections.Generic;
using SageCommonLib.Models.Paging;

namespace SageUserApi.Models
{
    /// <summary>The signed-in sales user as the business functions need it (internal id and role).</summary>
    public class SalesUserContext
    {
        public long Id { get; set; }
        public Guid PublicId { get; set; }
        public string Role { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool CanRequestCancellation { get; set; }
        public bool IsManager => Role == Globals.ApplicationDatabaseConstants.SalesRoles.SalesManager;
    }

    #region Catalog (what can be sold)

    public class CatalogPlan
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

    /// <summary>One seat range of a plan. Price and Cost are per seat for one plan term (Cost already falls back to the plan's).</summary>
    public class CatalogSeatPrice
    {
        public int MinSeats { get; set; }
        /// <summary>Null = "and above".</summary>
        public int? MaxSeats { get; set; }
        public decimal Price { get; set; }
        public decimal Cost { get; set; }
    }

    public class CatalogProduct
    {
        public long Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; }
        public List<CatalogPlan> Plans { get; set; } = new List<CatalogPlan>();
        /// <summary>Module / Solutions (DDL 037), active ones: when there are any, the order form asks for one. The plans
        /// are the product's, the same for every module.</summary>
        public List<CatalogModule> Modules { get; set; } = new List<CatalogModule>();
        /// <summary>What it is counted in, singular (e.g. Employee); null = Seat (DDL 042).</summary>
        public string UnitName { get; set; }
        /// <summary>Cyber Security products: the solution area (e.g. Endpoint Security); null = none (DDL 054).</summary>
        public string SolutionArea { get; set; }
        /// <summary>The distributor ("Disti", e.g. iValue); null = none (DDL 054).</summary>
        public string Distributor { get; set; }
        /// <summary>The product's own standard order form wording (DDL 041); null sections use the general text.</summary>
        public OrderWording Wording { get; set; }
    }

    /// <summary>A Module / Solution of a product, e.g. Freshworks "IT Service".</summary>
    public class CatalogModule
    {
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class CatalogCategory
    {
        public long Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public List<CatalogProduct> Products { get; set; } = new List<CatalogProduct>();
    }

    #endregion

    /// <summary>GET api/user/customers/i2k2?search=: one company found in i2k2.</summary>
    public class I2k2CompanyMatch
    {
        public long I2k2CompanyId { get; set; }
        public string Name { get; set; } = string.Empty;
        /// <summary>The contact person (i2k2's client_name), to tell companies of the same name apart.</summary>
        public string ContactName { get; set; }
        /// <summary>The Sage company already linked to it, if any.</summary>
        public Guid? SageId { get; set; }
    }

    /// <summary>GET api/user/customers/i2k2/{id}: one i2k2 company's details, to fill the form (null = i2k2 sent nothing usable).</summary>
    public class I2k2CompanyDetails
    {
        public long I2k2CompanyId { get; set; }
        public string CompanyName { get; set; }
        /// <summary>The contact person (i2k2's client_name).</summary>
        public string ContactName { get; set; }
        /// <summary>Only a valid email.</summary>
        public string Email { get; set; }
        /// <summary>10 digits, or null when i2k2's number is not a phone number.</summary>
        public string Phone { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string Country { get; set; }
        /// <summary>The Sage company already linked to it, if any.</summary>
        public Guid? SageId { get; set; }
        /// <summary>True: the details saved in Sage (the company is already there); false: i2k2's.</summary>
        public bool FromSage { get; set; }
    }

    /// <summary>A company, with the company page's extra fields.</summary>
    public class CustomerDto : SageCommonLib.Models.CompanyDetailsView
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string ContactPerson { get; set; }
        public string ContactDesignation { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string Gstin { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string Country { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; }
        public string CreatedByName { get; set; }
        /// <summary>Active sales to this customer (all sellers).</summary>
        public int SaleCount { get; set; }
    }

    public class SaleDto
    {
        public Guid Id { get; set; }
        public string SaleNumber { get; set; } = string.Empty;
        public Guid CustomerId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string PlanName { get; set; } = string.Empty;
        /// <summary>Module / Solution of the order (DDL 037), or null.</summary>
        public string ModuleName { get; set; }
        public Guid SellerId { get; set; }
        public string SellerName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal UnitCost { get; set; }
        public decimal ListAmount { get; set; }
        public decimal SaleAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        /// <summary>Discount as a percentage of the list amount (2 decimals).</summary>
        public decimal DiscountPercent { get; set; }
        public decimal CostAmount { get; set; }
        /// <summary>SaleAmount - CostAmount.</summary>
        public decimal Margin { get; set; }
        public string DurationUnit { get; set; } = string.Empty;
        public int DurationCount { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly RenewalDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Notes { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? CancelledAtUtc { get; set; }
        public string CancelledByName { get; set; }
        public string CancelReason { get; set; }
        /// <summary>A cancellation request is waiting for the manager.</summary>
        public bool HasPendingCancelRequest { get; set; }
        /// <summary>Saved with the New order form (such an order can be edited while active).</summary>
        public bool HasOrderForm { get; set; }
        /// <summary>Order form tracking (DDL 036): the stored status (Draft 1, Sent to DocuSign 2, Signed 3), and the status shown
        /// (DRAFT, SENT_DOCUSIGN, SIGNED or CANCELLED when the sale is cancelled). Null for a sale from the simple page.</summary>
        public int? TrackingStatusId { get; set; }
        public string TrackingCode { get; set; }
        public string TrackingName { get; set; }
        /// <summary>Free months of the order form (0 for a simple sale).</summary>
        public int FreeMonths { get; set; }
        /// <summary>SaleAmount + GST.</summary>
        public decimal TotalAmount { get; set; }
        /// <summary>The lead this order was made from (Lead Records > Generate Quote), if any.</summary>
        public string LeadNumber { get; set; }
        public Guid? LeadId { get; set; }
        /// <summary>Quotations (DDL 056): Pending, Approved or Rejected; null for an order saved directly. QuoteNumber is the QT
        /// number (SaleNumber is the same until it is approved, then the order number).</summary>
        public string QuoteStatus { get; set; }
        public string QuoteNumber { get; set; }
        /// <summary>When and by whom the quotation was approved or rejected.</summary>
        public DateTime? QuoteDecidedAtUtc { get; set; }
        public string QuoteDecidedByName { get; set; }
        /// <summary>Cancellation requests for this sale, newest first (single-sale view only).</summary>
        public List<CancelRequestDto> CancelRequests { get; set; }
    }

    /// <summary>A sales person's request to cancel one of their sales, approved or rejected by their manager.</summary>
    public class CancelRequestDto
    {
        public Guid Id { get; set; }
        public Guid SaleId { get; set; }
        public string SaleNumber { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public decimal SaleAmount { get; set; }
        public Guid RequestedById { get; set; }
        public string RequestedByName { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        /// <summary>Pending, Approved or Rejected.</summary>
        public string Status { get; set; } = string.Empty;
        public DateTime RequestedAtUtc { get; set; }
        public string DecidedByName { get; set; }
        public DateTime? DecidedAtUtc { get; set; }
        public string DecisionNote { get; set; }
    }

    /// <summary>A page of sales plus totals of the matching active sales.</summary>
    public class SalesPage : PagedResult<SaleDto>
    {
        public decimal TotalSaleAmount { get; set; }
        public decimal TotalMargin { get; set; }
    }

    /// <summary>Company rules for recording a sale (Admin Panel > Settings).</summary>
    public class SalesRules
    {
        /// <summary>Largest discount allowed, in % of the list amount (100 = no limit).</summary>
        public decimal MaxDiscountPercent { get; set; } = 100;
        /// <summary>How many days in the past a start date may be.</summary>
        public int MaxBackdateDays { get; set; } = 365;
        public string SaleNumberPrefix { get; set; } = "S";
    }

    /// <summary>A sales person in the signed-in manager's team (for the Team sales filter).</summary>
    public class TeamMember
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        /// <summary>May ask for their sales to be cancelled (the manager approves or rejects).</summary>
        public bool CanRequestCancellation { get; set; }
        /// <summary>Requests from this person waiting for the manager.</summary>
        public int PendingRequests { get; set; }
    }
}
