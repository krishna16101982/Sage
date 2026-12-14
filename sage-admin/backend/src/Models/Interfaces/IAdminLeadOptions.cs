using System.Collections.Generic;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.AdminLeadOptions"/>.</summary>
    public interface IAdminLeadOptions
    {
        List<AdminLeadOption> Statuses { get; set; }
        List<AdminLeadOption> Products { get; set; }
        List<AdminLeadOption> SalesUsers { get; set; }
    }
}
