using System;
using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>GET api/admin/leads/summary: the Admin dashboard (from dbo.usp_Lead_Summary), all leads or one sales user's.</summary>
    public class LeadSummary : ILeadSummary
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
