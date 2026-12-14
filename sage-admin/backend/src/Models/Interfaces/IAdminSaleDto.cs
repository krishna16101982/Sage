using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;
using SageCommonLib.Models.Paging;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.AdminSaleDto"/>.</summary>
    public interface IAdminSaleDto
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
        string SellerRole { get; set; }
        string ManagerName { get; set; }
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
        decimal GstPercent { get; set; }
        decimal TaxAmount { get; set; }
        decimal TotalAmount { get; set; }
        decimal OtcAmount { get; set; }
        decimal? PriceListUnitPrice { get; set; }
        int FreeMonths { get; set; }
        string TrackingCode { get; set; }
        string TrackingName { get; set; }
        string QuoteNumber { get; set; }
        string QuoteStatus { get; set; }
        AdminOrderDetails OrderDetails { get; set; }
    }
}
