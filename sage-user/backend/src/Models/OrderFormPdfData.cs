using System;
using System.IO;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>Everything printed on the order form PDF, read from the saved order.</summary>
    public class OrderFormPdfData : IOrderFormPdfData
    {
        /// <summary>"Order form", or "Quotation" for a quotation that is not approved yet (DDL 056).</summary>
        public string DocumentName { get; set; } = "Order form";
        public string SaleNumber { get; set; }
        public DateOnly OrderDate { get; set; }
        public DateOnly StartDate { get; set; }
        /// <summary>The last day: renewal date less one day.</summary>
        public DateOnly EndDate { get; set; }
        public int TermMonths { get; set; }
        public int FreeMonths { get; set; }
        public string CustomerName { get; set; }
        public string ProductCode { get; set; }
        public string PocName { get; set; }
        public string PocEmail { get; set; }
        public OrderContact PrimaryContact { get; set; }
        public string BillingFrequency { get; set; }
        public string BillingMethod { get; set; }
        public string PaymentMethod { get; set; }
        public string PaymentTerm { get; set; }
        public string Currency { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        /// <summary>How a base + extra price was worked out (Sales.PriceNote), printed under the product; null for normal prices.</summary>
        public string PriceNote { get; set; }
        public decimal ListAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal SaleAmount { get; set; }
        /// <summary>One Time Charge (DDL 049), added before GST; 0 = none.</summary>
        public decimal OtcAmount { get; set; }
        public decimal GstPercent { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public int? IncludedItemQuantity { get; set; }
        public OrderWording Wording { get; set; }
        /// <summary>The order's module (DDL 037), or null.</summary>
        public string ModuleName { get; set; }
        /// <summary>Logo of the module, else of the product: the PNG file at its LogoPath (DDL 044); null = none.</summary>
        public byte[] ProductLogo { get; set; }
    }
}
