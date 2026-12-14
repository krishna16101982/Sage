using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models.Filter
{
    /// <summary>Query string of GET api/user/sales.</summary>
    public class SaleFilter : HttpPaging, ISaleFilter
    {
        /// <summary>"mine" (default) or "team" (sales managers only).</summary>
        public string Scope { get; set; }
        /// <summary>Team scope only: one team member's sales.</summary>
        public Guid? SellerId { get; set; }
        public string Search { get; set; }
        /// <summary>Active or Cancelled; anything else means both.</summary>
        public string Status { get; set; }
        public DateOnly? SoldFrom { get; set; }
        public DateOnly? SoldTo { get; set; }
        /// <summary>true: quotations (Quotations page) instead of orders; QuoteStatus Pending / Approved / Rejected narrows them.</summary>
        public bool Quotes { get; set; }
        public string QuoteStatus { get; set; }
    }
}
