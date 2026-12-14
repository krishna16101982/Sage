using System.Collections.Generic;
using System;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.LeadSummaryItem"/>.</summary>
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
