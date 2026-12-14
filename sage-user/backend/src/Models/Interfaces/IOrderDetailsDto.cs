using System.Collections.Generic;
using System;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.OrderDetailsDto"/>.</summary>
    public interface IOrderDetailsDto
    {
        Guid SaleId { get; set; }
        bool HasOrderForm { get; set; }
        decimal GstPercent { get; set; }
        decimal TaxAmount { get; set; }
        decimal TotalAmount { get; set; }
        decimal OtcAmount { get; set; }
        decimal? PriceListUnitPrice { get; set; }
        int FreeMonths { get; set; }
        string BillingFrequency { get; set; }
        string BillingMethod { get; set; }
        string PaymentMethod { get; set; }
        string PaymentTerm { get; set; }
        string Currency { get; set; }
        OrderContact PrimaryContact { get; set; }
        OrderContact BillingContact { get; set; }
        string BillToAddress { get; set; }
        OrderWording Wording { get; set; }
        int? PriceFiscalYear { get; set; }
        string PriceSeatRange { get; set; }
        int? IncludedItemQuantity { get; set; }
        long CategoryId { get; set; }
        long ProductId { get; set; }
        long PlanId { get; set; }
        long? ModuleId { get; set; }
        string ModuleName { get; set; }
        int? BillingFrequencyId { get; set; }
        int? BillingMethodId { get; set; }
        int? PaymentMethodId { get; set; }
        int? PaymentTermId { get; set; }
        int? CurrencyId { get; set; }
        int OrderFiscalYear { get; set; }
        bool CanEdit { get; set; }
        int? TrackingStatusId { get; set; }
        string TrackingCode { get; set; }
        string TrackingName { get; set; }
    }
}
