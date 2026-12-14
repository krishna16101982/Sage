using System.Collections.Generic;
using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.SaleDto"/>.</summary>
    public interface ISaleDto
    {
        Guid Id { get; set; }
        string SaleNumber { get; set; }
        Guid CustomerId { get; set; }
        string CustomerName { get; set; }
        string CategoryName { get; set; }
        string ProductName { get; set; }
        string PlanName { get; set; }
        string ModuleName { get; set; }
        Guid SellerId { get; set; }
        string SellerName { get; set; }
        int Quantity { get; set; }
        decimal UnitPrice { get; set; }
        decimal UnitCost { get; set; }
        decimal ListAmount { get; set; }
        decimal SaleAmount { get; set; }
        decimal DiscountAmount { get; set; }
        decimal DiscountPercent { get; set; }
        decimal CostAmount { get; set; }
        decimal Margin { get; set; }
        string DurationUnit { get; set; }
        int DurationCount { get; set; }
        DateOnly StartDate { get; set; }
        DateOnly RenewalDate { get; set; }
        string Status { get; set; }
        string Notes { get; set; }
        DateTime CreatedAtUtc { get; set; }
        DateTime? CancelledAtUtc { get; set; }
        string CancelledByName { get; set; }
        string CancelReason { get; set; }
        bool HasPendingCancelRequest { get; set; }
        bool HasOrderForm { get; set; }
        int? TrackingStatusId { get; set; }
        string TrackingCode { get; set; }
        string TrackingName { get; set; }
        int FreeMonths { get; set; }
        decimal TotalAmount { get; set; }
        string LeadNumber { get; set; }
        Guid? LeadId { get; set; }
        string QuoteStatus { get; set; }
        string QuoteNumber { get; set; }
        DateTime? QuoteDecidedAtUtc { get; set; }
        string QuoteDecidedByName { get; set; }
        List<CancelRequestDto> CancelRequests { get; set; }
    }
}
