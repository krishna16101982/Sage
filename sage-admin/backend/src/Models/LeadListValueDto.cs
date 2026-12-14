using System;
using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>One value of a lead list (dbo.LeadProducts, dbo.LeadSources or dbo.LeadBillingCycles).</summary>
    public class LeadListValueDto : ILeadListValueDto
    {
        public int Id { get; set; }
        /// <summary>Product, Source or BillingCycle.</summary>
        public string List { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int SortOrder { get; set; }
        public bool IsActive { get; set; }
        /// <summary>Leads that use this value (a value in use is turned off, not removed).</summary>
        public int UsedBy { get; set; }
        /// <summary>Products: the product category (DDL 055); null = none (listed under every category).</summary>
        public long? CategoryId { get; set; }
        public string CategoryName { get; set; }
        public DateTime? UpdatedAtUtc { get; set; }
    }
}
