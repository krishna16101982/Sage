using System.Collections.Generic;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.AdminLeadDto"/>.</summary>
    public interface IAdminLeadDto
    {
        Guid Id { get; set; }
        string LeadNumber { get; set; }
        Guid CompanyId { get; set; }
        string CompanyName { get; set; }
        string ClientName { get; set; }
        string ClientEmail { get; set; }
        string ClientPhone { get; set; }
        string ProductNames { get; set; }
        string SourceName { get; set; }
        string Requirement { get; set; }
        string StatusCode { get; set; }
        string StatusName { get; set; }
        string TypeName { get; set; }
        string GeneratedByName { get; set; }
        string AssignedName { get; set; }
        string CreatedByName { get; set; }
        decimal? MonthlyExpectedRevenue { get; set; }
        DateOnly? NextFollowUpDate { get; set; }
        DateOnly LeadDate { get; set; }
        DateOnly? ClosingDate { get; set; }
        int AgingDays { get; set; }
        Guid? SaleId { get; set; }
        string SaleNumber { get; set; }
        Guid? QuoteId { get; set; }
        string QuoteNumber { get; set; }
        string QuoteStatus { get; set; }
        DateTime CreatedAtUtc { get; set; }
        DateTime? UpdatedAtUtc { get; set; }
    }
}
