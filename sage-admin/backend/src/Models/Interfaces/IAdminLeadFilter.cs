using System.Collections.Generic;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.Filter.AdminLeadFilter"/>.</summary>
    public interface IAdminLeadFilter
    {
        string Search { get; set; }
        int? StatusId { get; set; }
        int? ProductId { get; set; }
        Guid? AssignedId { get; set; }
        Guid? GeneratedById { get; set; }
        DateOnly? From { get; set; }
        DateOnly? To { get; set; }
    }
}
