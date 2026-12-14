using System;
using SageCommonLib.Models.Paging;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>One sale as the Admin Panel sees it (all sellers).</summary>
    /// <summary>One entry of a sale's log (dbo.QuotationUpdates): Created, Tracking, Status (approved / rejected) or Comment.</summary>
    public class AdminSaleUpdateDto : IAdminSaleUpdateDto
    {
        public long Id { get; set; }
        public string Kind { get; set; }
        public string OldValue { get; set; }
        public string NewValue { get; set; }
        /// <summary>Created: the old order number; Status: the order number when approved.</summary>
        public string Note { get; set; }
        public string ByName { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }
}
