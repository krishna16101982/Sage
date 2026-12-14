using System;
using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>One row of Admin Panel > Sales > Leads (read-only; every sales user's leads).</summary>
    public class AdminLeadDto : IAdminLeadDto
    {
        public Guid Id { get; set; }
        public string LeadNumber { get; set; } = string.Empty;
        public Guid CompanyId { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string ClientName { get; set; }
        public string ClientEmail { get; set; }
        public string ClientPhone { get; set; }
        public string ProductNames { get; set; }
        public string SourceName { get; set; }
        public string Requirement { get; set; }
        public string StatusCode { get; set; } = string.Empty;
        public string StatusName { get; set; } = string.Empty;
        public string TypeName { get; set; }
        public string GeneratedByName { get; set; }
        public string AssignedName { get; set; }
        public string CreatedByName { get; set; }
        /// <summary>INR a month.</summary>
        public decimal? MonthlyExpectedRevenue { get; set; }
        public DateOnly? NextFollowUpDate { get; set; }
        /// <summary>Created date of the lead.</summary>
        public DateOnly LeadDate { get; set; }
        public DateOnly? ClosingDate { get; set; }
        public int AgingDays { get; set; }
        /// <summary>The order made from the lead, if any.</summary>
        public Guid? SaleId { get; set; }
        public string SaleNumber { get; set; }
        /// <summary>The lead's latest quotation (QT-…) and its status: Pending, Approved (then SaleId is its order) or Rejected.</summary>
        public Guid? QuoteId { get; set; }
        public string QuoteNumber { get; set; }
        public string QuoteStatus { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? UpdatedAtUtc { get; set; }
    }
}
