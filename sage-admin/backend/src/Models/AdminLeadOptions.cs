using System;
using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>GET api/admin/leads/options: the filters of the Leads page.</summary>
    public class AdminLeadOptions : IAdminLeadOptions
    {
        public List<AdminLeadOption> Statuses { get; set; } = new List<AdminLeadOption>();
        public List<AdminLeadOption> Products { get; set; } = new List<AdminLeadOption>();
        public List<AdminLeadOption> SalesUsers { get; set; } = new List<AdminLeadOption>();
    }
}
