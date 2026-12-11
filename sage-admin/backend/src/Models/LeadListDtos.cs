using System;
using System.Collections.Generic;

namespace SageAdminApi.Models
{
    /// <summary>One value of a lead list (dbo.LeadProducts, dbo.LeadSources or dbo.LeadBillingCycles).</summary>
    public class LeadListValueDto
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

    /// <summary>A product category, for the lead Products list's category drop-down.</summary>
    public class LeadListCategory
    {
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }

    /// <summary>A lead list with its values in order.</summary>
    public class LeadList
    {
        public string List { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public List<LeadListValueDto> Values { get; set; } = new List<LeadListValueDto>();
        /// <summary>Products only: the product categories to choose from (null for the other lists).</summary>
        public List<LeadListCategory> Categories { get; set; }
    }
}

namespace SageAdminApi.Models.HttpPost
{
    /// <summary>POST / PUT api/admin/lead-lists: one value of a lead list.</summary>
    public class HttpLeadListValuePostParams
    {
        /// <summary>Product, Source or BillingCycle.</summary>
        public string List { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
        /// <summary>Products only: the product category (null = none).</summary>
        public long? CategoryId { get; set; }
    }
}

namespace SageAdminApi.Models
{
    /// <summary>One figure of the lead dashboard (a status, source, aging bucket, lead type or product).</summary>
    public class LeadSummaryItem
    {
        public int Id { get; set; }
        public string Code { get; set; }
        public string Name { get; set; } = string.Empty;
        /// <summary>Leads.</summary>
        public int Total { get; set; }
        /// <summary>Won leads.</summary>
        public int Won { get; set; }
        /// <summary>Monthly expected revenue of the won leads (INR).</summary>
        public decimal Revenue { get; set; }
    }

    /// <summary>GET api/admin/leads/summary: the Admin dashboard (from dbo.usp_Lead_Summary), all leads or one sales user's.</summary>
    public class LeadSummary
    {
        public int TotalLeads { get; set; }
        public int WonLeads { get; set; }
        /// <summary>Won ÷ total leads, in % (2 decimals); 0 when there are no leads.</summary>
        public decimal ConversionRate { get; set; }
        /// <summary>Monthly expected revenue of the won leads, and the same × 12.</summary>
        public decimal WonRevenueMonthly { get; set; }
        public decimal WonRevenueAnnualized { get; set; }
        public List<LeadSummaryItem> Statuses { get; set; } = new List<LeadSummaryItem>();
        public List<LeadSummaryItem> Sources { get; set; } = new List<LeadSummaryItem>();
        public List<LeadSummaryItem> Aging { get; set; } = new List<LeadSummaryItem>();
        public List<LeadSummaryItem> Types { get; set; } = new List<LeadSummaryItem>();
        /// <summary>Won leads and their monthly revenue per product.</summary>
        public List<LeadSummaryItem> Products { get; set; } = new List<LeadSummaryItem>();
    }
}

namespace SageAdminApi.Models
{
    /// <summary>One row of Admin Panel > Sales > Leads (read-only; every sales user's leads).</summary>
    public class AdminLeadDto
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

    /// <summary>A value of one of the lead filters.</summary>
    public class AdminLeadOption
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        /// <summary>Sales users: not active any more (still listed, for old leads).</summary>
        public bool IsActive { get; set; } = true;
    }

    /// <summary>GET api/admin/leads/options: the filters of the Leads page.</summary>
    public class AdminLeadOptions
    {
        public List<AdminLeadOption> Statuses { get; set; } = new List<AdminLeadOption>();
        public List<AdminLeadOption> Products { get; set; } = new List<AdminLeadOption>();
        public List<AdminLeadOption> SalesUsers { get; set; } = new List<AdminLeadOption>();
    }
}

namespace SageAdminApi.Models.Filter
{
    /// <summary>Query string of GET api/admin/leads.</summary>
    public class AdminLeadFilter : SageCommonLib.Models.Paging.HttpPaging
    {
        /// <summary>Lead number, company, client or person name.</summary>
        public string Search { get; set; }
        public int? StatusId { get; set; }
        public int? ProductId { get; set; }
        public Guid? AssignedId { get; set; }
        public Guid? GeneratedById { get; set; }
        /// <summary>The lead's created date.</summary>
        public DateOnly? From { get; set; }
        public DateOnly? To { get; set; }
    }
}
