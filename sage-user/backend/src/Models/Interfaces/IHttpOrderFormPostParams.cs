using System;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.HttpPost.HttpOrderFormPostParams"/>.</summary>
    public interface IHttpOrderFormPostParams
    {
        Guid? CustomerId { get; set; }
        long PlanId { get; set; }
        long? ModuleId { get; set; }
        int Quantity { get; set; }
        decimal? SaleAmount { get; set; }
        decimal? DiscountAmount { get; set; }
        decimal? UnitPrice { get; set; }
        decimal? SalePrice { get; set; }
        decimal OtcAmount { get; set; }
        string DurationUnit { get; set; }
        int? DurationCount { get; set; }
        DateOnly? StartDate { get; set; }
        DateOnly? RenewalDate { get; set; }
        string Notes { get; set; }
        decimal? GstPercent { get; set; }
        int FreeMonths { get; set; }
        int BillingFrequencyId { get; set; }
        int BillingMethodId { get; set; }
        int PaymentMethodId { get; set; }
        int PaymentTermId { get; set; }
        int CurrencyId { get; set; }
        OrderContactParams PrimaryContact { get; set; }
        OrderContactParams BillingContact { get; set; }
        bool BillingSameAsPrimary { get; set; }
        string BillToAddress { get; set; }
        OrderWording Wording { get; set; }
        int? IncludedItemQuantity { get; set; }
        Guid? LeadId { get; set; }
        int? TrackingStatusId { get; set; }
        string CancelReason { get; set; }
    }
}
