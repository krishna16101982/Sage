using System.IO;
using System;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.OrderFormPdfData"/>.</summary>
    public interface IOrderFormPdfData
    {
        string DocumentName { get; set; }
        string SaleNumber { get; set; }
        DateOnly OrderDate { get; set; }
        DateOnly StartDate { get; set; }
        DateOnly EndDate { get; set; }
        int TermMonths { get; set; }
        int FreeMonths { get; set; }
        string CustomerName { get; set; }
        string ProductCode { get; set; }
        string PocName { get; set; }
        string PocEmail { get; set; }
        OrderContact PrimaryContact { get; set; }
        string BillingFrequency { get; set; }
        string BillingMethod { get; set; }
        string PaymentMethod { get; set; }
        string PaymentTerm { get; set; }
        string Currency { get; set; }
        int Quantity { get; set; }
        decimal UnitPrice { get; set; }
        string PriceNote { get; set; }
        decimal ListAmount { get; set; }
        decimal DiscountAmount { get; set; }
        decimal SaleAmount { get; set; }
        decimal OtcAmount { get; set; }
        decimal GstPercent { get; set; }
        decimal TaxAmount { get; set; }
        decimal TotalAmount { get; set; }
        int? IncludedItemQuantity { get; set; }
        OrderWording Wording { get; set; }
        string ModuleName { get; set; }
        byte[] ProductLogo { get; set; }
    }
}
