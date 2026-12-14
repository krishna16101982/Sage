using System.Collections.Generic;
using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.HttpPost.HttpLeadPostParams"/>.</summary>
    public interface IHttpLeadPostParams
    {
        Guid? CustomerId { get; set; }
        string ClientName { get; set; }
        string ClientDesignation { get; set; }
        string ClientEmail { get; set; }
        string ClientPhone { get; set; }
        string SecondaryClientName { get; set; }
        string SecondaryClientDesignation { get; set; }
        string SecondaryClientEmail { get; set; }
        string SecondaryClientPhone { get; set; }
        List<int> ProductIds { get; set; }
        int? ProductId { get; set; }
        int? SourceId { get; set; }
        string Requirement { get; set; }
        int StatusId { get; set; }
        int? TypeId { get; set; }
        Guid? GeneratedById { get; set; }
        Guid? AssignedId { get; set; }
        decimal? MonthlyExpectedRevenue { get; set; }
        int? BillingCycleId { get; set; }
        DateOnly? NextFollowUpDate { get; set; }
        DateOnly? LeadDate { get; set; }
        DateOnly? ClosingDate { get; set; }
        string Remarks { get; set; }
        string ClientAddress { get; set; }
        string ClientCity { get; set; }
        string ClientState { get; set; }
        string ClientCountry { get; set; }
        string Website { get; set; }
        string FollowUpTime { get; set; }
        string StatusReason { get; set; }
    }
}
