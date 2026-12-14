using System.Collections.Generic;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.LeadSummaryItem"/>.</summary>
    public interface ILeadSummaryItem
    {
        int Id { get; set; }
        string Code { get; set; }
        string Name { get; set; }
        int Total { get; set; }
        int Won { get; set; }
        decimal Revenue { get; set; }
    }
}
