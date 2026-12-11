using System;
using System.Collections.Generic;
using SageCommonLib.Models.Paging;

namespace SageUserApi.Models.HttpPost
{
    /// <summary>
    /// Body of POST / PUT api/user/leads. The company (CustomerId) is only read when the lead is added.
    /// The lead form (New Lead / lead details page) does not show designation, secondary client, lead type, lead generated
    /// by, billing cycle, created date and remarks: left out (null), a new lead gets Self Working, the signed-in user and
    /// today, and a changed lead keeps what it has. Assigned person: the signed-in user when a new lead leaves it out.
    /// </summary>
    public class HttpLeadPostParams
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

    /// <summary>Body of POST api/user/leads/{id}/comments.</summary>
    public class HttpLeadCommentPostParams
    {
        public string Comment { get; set; }
    }
}

namespace SageUserApi.Models.Filter
{
    /// <summary>Query string of GET api/user/leads (paged in dbo.usp_Lead_GetPaged).</summary>
    public class LeadFilter : HttpPaging
    {
        /// <summary>Lead number, company, client or person name.</summary>
        public string Search { get; set; }
        public int? StatusId { get; set; }
        public int? ProductId { get; set; }
        public Guid? AssignedId { get; set; }
        public Guid? GeneratedById { get; set; }
        /// <summary>lt7, 7to30, 31to60 or gt60 (days since the created date).</summary>
        public string Aging { get; set; }
        public DateOnly? From { get; set; }
        public DateOnly? To { get; set; }
        /// <summary>Only leads no order was made from yet (the order form's lead picker).</summary>
        public bool WithoutOrder { get; set; }
    }
}
