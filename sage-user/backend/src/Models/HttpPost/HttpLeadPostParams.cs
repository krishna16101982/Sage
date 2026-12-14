using System;
using System.Collections.Generic;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models.HttpPost
{
    /// <summary>
    /// Body of POST / PUT api/user/leads. The company (CustomerId) is only read when the lead is added.
    /// The lead form (New Lead / lead details page) does not show designation, secondary client, lead type, lead generated
    /// by, billing cycle, created date and remarks: left out (null), a new lead gets Self Working, the signed-in user and
    /// today, and a changed lead keeps what it has. Assigned person: the signed-in user when a new lead leaves it out.
    /// </summary>
    public class HttpLeadPostParams : IHttpLeadPostParams
    {
        public Guid? CustomerId { get; set; }
        public string ClientName { get; set; }
        public string ClientDesignation { get; set; }
        public string ClientEmail { get; set; }
        public string ClientPhone { get; set; }
        public string SecondaryClientName { get; set; }
        public string SecondaryClientDesignation { get; set; }
        public string SecondaryClientEmail { get; set; }
        public string SecondaryClientPhone { get; set; }
        /// <summary>The lead's products (several allowed). ProductId: one product, read only when ProductIds is left out.</summary>
        public List<int> ProductIds { get; set; }
        public int? ProductId { get; set; }
        public int? SourceId { get; set; }
        public string Requirement { get; set; }
        public int StatusId { get; set; }
        public int? TypeId { get; set; }
        public Guid? GeneratedById { get; set; }
        public Guid? AssignedId { get; set; }
        public decimal? MonthlyExpectedRevenue { get; set; }
        public int? BillingCycleId { get; set; }
        public DateOnly? NextFollowUpDate { get; set; }
        /// <summary>"Created Date" on the form.</summary>
        public DateOnly? LeadDate { get; set; }
        public DateOnly? ClosingDate { get; set; }
        public string Remarks { get; set; }
        public string ClientAddress { get; set; }
        public string ClientCity { get; set; }
        public string ClientState { get; set; }
        public string ClientCountry { get; set; }
        public string Website { get; set; }
        /// <summary>"HH:mm" (24-hour).</summary>
        public string FollowUpTime { get; set; }
        /// <summary>Why the lead is junk (Lost / Disqualified).</summary>
        public string StatusReason { get; set; }
    }
}
