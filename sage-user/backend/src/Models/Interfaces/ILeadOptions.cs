using System.Collections.Generic;
using System;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.LeadOptions"/>.</summary>
    public interface ILeadOptions
    {
        List<LeadCategoryOption> Categories { get; set; }
        List<LeadListOption> Products { get; set; }
        List<LeadListOption> Sources { get; set; }
        List<LeadListOption> BillingCycles { get; set; }
        List<LeadFixedOption> Statuses { get; set; }
        List<LeadFixedOption> Types { get; set; }
        List<SalesUserOption> SalesUsers { get; set; }
    }
}
