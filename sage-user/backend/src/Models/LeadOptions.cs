using System;
using System.Collections.Generic;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>GET api/user/leads/options: the lists of the lead form and filters.</summary>
    public class LeadOptions : ILeadOptions
    {
        /// <summary>The product categories that have active lead products, in order.</summary>
        public List<LeadCategoryOption> Categories { get; set; } = new List<LeadCategoryOption>();
        public List<LeadListOption> Products { get; set; } = new List<LeadListOption>();
        public List<LeadListOption> Sources { get; set; } = new List<LeadListOption>();
        public List<LeadListOption> BillingCycles { get; set; } = new List<LeadListOption>();
        public List<LeadFixedOption> Statuses { get; set; } = new List<LeadFixedOption>();
        public List<LeadFixedOption> Types { get; set; } = new List<LeadFixedOption>();
        public List<SalesUserOption> SalesUsers { get; set; } = new List<SalesUserOption>();
    }
}
