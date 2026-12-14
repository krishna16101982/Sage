using System.Collections.Generic;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.LeadSummary"/>.</summary>
    public interface ILeadSummary
    {
        int TotalLeads { get; set; }
        int WonLeads { get; set; }
        decimal ConversionRate { get; set; }
        decimal WonRevenueMonthly { get; set; }
        decimal WonRevenueAnnualized { get; set; }
        List<LeadSummaryItem> Statuses { get; set; }
        List<LeadSummaryItem> Sources { get; set; }
        List<LeadSummaryItem> Aging { get; set; }
        List<LeadSummaryItem> Types { get; set; }
        List<LeadSummaryItem> Products { get; set; }
    }
}
