using System;
using System.Collections.Generic;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>A sales person's request to cancel one of their sales, approved or rejected by their manager.</summary>
    public class CancelRequestDto : ICancelRequestDto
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
}
