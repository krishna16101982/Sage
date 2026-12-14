using System;
using System.Collections.Generic;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    public class SaleDto : ISaleDto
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
}
