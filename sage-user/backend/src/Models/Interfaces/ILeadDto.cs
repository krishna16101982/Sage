using System.Collections.Generic;
using System;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.LeadDto"/>.</summary>
    public interface ILeadDto
    {
        Guid Id { get; set; }
        string LeadNumber { get; set; }
        Guid CompanyId { get; set; }
        string CompanyName { get; set; }
        string ClientName { get; set; }
        string ClientDesignation { get; set; }
        string ClientEmail { get; set; }
        string ClientPhone { get; set; }
        string SecondaryClientName { get; set; }
        string SecondaryClientDesignation { get; set; }
        string SecondaryClientEmail { get; set; }
        string SecondaryClientPhone { get; set; }
        int? ProductId { get; set; }
        string ProductName { get; set; }
        List<int> ProductIds { get; set; }
        string ProductNames { get; set; }
        int? SourceId { get; set; }
        string SourceName { get; set; }
        string Requirement { get; set; }
        int StatusId { get; set; }
        string StatusCode { get; set; }
        string StatusName { get; set; }
        int TypeId { get; set; }
        string TypeName { get; set; }
        Guid GeneratedById { get; set; }
        string GeneratedByName { get; set; }
        Guid AssignedId { get; set; }
        string AssignedName { get; set; }
        decimal? MonthlyExpectedRevenue { get; set; }
        int? BillingCycleId { get; set; }
        string BillingCycleName { get; set; }
        DateOnly? NextFollowUpDate { get; set; }
        DateOnly LeadDate { get; set; }
        DateOnly? ClosingDate { get; set; }
        string Remarks { get; set; }
        string ClientAddress { get; set; }
        string ClientCity { get; set; }
        string ClientState { get; set; }
        string ClientCountry { get; set; }
        string Website { get; set; }
        string FollowUpTime { get; set; }
        string StatusReason { get; set; }
        int AgingDays { get; set; }
        Guid? SaleId { get; set; }
        string SaleNumber { get; set; }
        string CreatedByName { get; set; }
        DateTime CreatedAtUtc { get; set; }
        DateTime? UpdatedAtUtc { get; set; }
        bool CanEdit { get; set; }
        bool CanDelete { get; set; }
        bool CanOrder { get; set; }
        Guid? QuoteId { get; set; }
        string QuoteNumber { get; set; }
        string QuoteStatus { get; set; }
    }
}
