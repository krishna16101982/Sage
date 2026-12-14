using System;
using System.Collections.Generic;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>GET api/user/order-form/{saleId}: the order-form details saved on a sale (null fields for a simple sale).</summary>
    public class OrderDetailsDto : IOrderDetailsDto
    {
        public Guid SaleId { get; set; }
        /// <summary>True when the sale was recorded with the order form.</summary>
        public bool HasOrderForm { get; set; }
        public decimal GstPercent { get; set; }
        /// <summary>GST on SaleAmount + OtcAmount.</summary>
        public decimal TaxAmount { get; set; }
        /// <summary>SaleAmount + OtcAmount + TaxAmount.</summary>
        public decimal TotalAmount { get; set; }
        /// <summary>One Time Charge (DDL 049), before GST; 0 = none.</summary>
        public decimal OtcAmount { get; set; }
        /// <summary>The price list's unit price for the paid term when the order was saved (DDL 049); null = older orders
        /// (the sale's UnitPrice). The sale's UnitPrice is the Sale Price.</summary>
        public decimal? PriceListUnitPrice { get; set; }
        public int FreeMonths { get; set; }
        public string BillingFrequency { get; set; }
        public string BillingMethod { get; set; }
        public string PaymentMethod { get; set; }
        public string PaymentTerm { get; set; }
        public string Currency { get; set; }
        public OrderContact PrimaryContact { get; set; }
        public OrderContact BillingContact { get; set; }
        public string BillToAddress { get; set; }
        /// <summary>The wording this order was saved with (null for a sale from the simple page).</summary>
        public OrderWording Wording { get; set; }
        /// <summary>Seat-priced plans: the financial year (2027 = FY27) and seat range the price came from, e.g. "10-19" or "50000+". Null = the plan's single price.</summary>
        public int? PriceFiscalYear { get; set; }
        public string PriceSeatRange { get; set; }
        /// <summary>Quantity of the included item (e.g. 1000 Team Link Extend seats), or null.</summary>
        public int? IncludedItemQuantity { get; set; }

        // What the Edit page needs to fill the order form again.
        public long CategoryId { get; set; }
        public long ProductId { get; set; }
        public long PlanId { get; set; }
        /// <summary>Module / Solution of the order (DDL 037), or null.</summary>
        public long? ModuleId { get; set; }
        public string ModuleName { get; set; }
        public int? BillingFrequencyId { get; set; }
        public int? BillingMethodId { get; set; }
        public int? PaymentMethodId { get; set; }
        public int? PaymentTermId { get; set; }
        public int? CurrencyId { get; set; }
        /// <summary>Financial year of the order date (India time; 2027 = FY27). An edit is priced with this year's seat prices.</summary>
        public int OrderFiscalYear { get; set; }
        /// <summary>The order can be edited: saved with the order form, active, no cancellation request waiting.</summary>
        public bool CanEdit { get; set; }
        /// <summary>Stored tracking status (1-3) and the one shown (CANCELLED when the sale is cancelled).</summary>
        public int? TrackingStatusId { get; set; }
        public string TrackingCode { get; set; }
        public string TrackingName { get; set; }
    }
}
