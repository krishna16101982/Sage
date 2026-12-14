using System;
using System.Collections.Generic;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>One figure of the lead dashboard (a status, a source, an aging bucket, a lead type or a product).</summary>
    public class LeadSummaryItem : ILeadSummaryItem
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
}
