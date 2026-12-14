using System;
using System.Collections.Generic;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>One lead (Lead Records). Can* say what the signed-in user may do with it.</summary>
    public class LeadDto : ILeadDto
    {
        public Guid Id { get; set; }
        public string LeadNumber { get; set; } = string.Empty;
        public Guid CompanyId { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string ClientName { get; set; }
        public string ClientDesignation { get; set; }
        public string ClientEmail { get; set; }
        public string ClientPhone { get; set; }
        public string SecondaryClientName { get; set; }
        public string SecondaryClientDesignation { get; set; }
        public string SecondaryClientEmail { get; set; }
        public string SecondaryClientPhone { get; set; }
        /// <summary>The first product (the dashboard counts by it).</summary>
        public int? ProductId { get; set; }
        public string ProductName { get; set; }
        /// <summary>Every product of the lead, and their names ("A, B").</summary>
        public List<int> ProductIds { get; set; } = new List<int>();
        public string ProductNames { get; set; }
        public int? SourceId { get; set; }
        public string SourceName { get; set; }
        public string Requirement { get; set; }
        public int StatusId { get; set; }
        /// <summary>OPEN, WARM, WON, LOST, HOLD or DISQUALIFIED.</summary>
        public string StatusCode { get; set; } = string.Empty;
        public string StatusName { get; set; } = string.Empty;
        public int TypeId { get; set; }
        public string TypeName { get; set; } = string.Empty;
        public Guid GeneratedById { get; set; }
        public string GeneratedByName { get; set; } = string.Empty;
        public Guid AssignedId { get; set; }
        public string AssignedName { get; set; } = string.Empty;
        public decimal? MonthlyExpectedRevenue { get; set; }
        public int? BillingCycleId { get; set; }
        public string BillingCycleName { get; set; }
        public DateOnly? NextFollowUpDate { get; set; }
        public DateOnly LeadDate { get; set; }
        public DateOnly? ClosingDate { get; set; }
        public string Remarks { get; set; }
        public string ClientAddress { get; set; }
        public string ClientCity { get; set; }
        public string ClientState { get; set; }
        public string ClientCountry { get; set; }
        public string Website { get; set; }
        /// <summary>"HH:mm".</summary>
        public string FollowUpTime { get; set; }
        /// <summary>Why the lead is junk (Lost / Disqualified).</summary>
        public string StatusReason { get; set; }
        /// <summary>Days since the created date (India time).</summary>
        public int AgingDays { get; set; }
        /// <summary>The order made from this lead, if any.</summary>
        public Guid? SaleId { get; set; }
        public string SaleNumber { get; set; }
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? UpdatedAtUtc { get; set; }
        /// <summary>The creator or the creator's manager.</summary>
        public bool CanEdit { get; set; }
        /// <summary>CanEdit and a sales manager.</summary>
        public bool CanDelete { get; set; }
        /// <summary>No order made from the lead yet: Generate Quote (the order form) is offered.</summary>
        public bool CanOrder { get; set; }
        /// <summary>The lead's latest quotation (DDL 056): Pending, Approved or Rejected.</summary>
        public Guid? QuoteId { get; set; }
        public string QuoteNumber { get; set; }
        public string QuoteStatus { get; set; }
    }
}
