using System.Collections.Generic;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.LeadListValueDto"/>.</summary>
    public interface ILeadListValueDto
    {
        int Id { get; set; }
        string List { get; set; }
        string Name { get; set; }
        int SortOrder { get; set; }
        bool IsActive { get; set; }
        int UsedBy { get; set; }
        long? CategoryId { get; set; }
        string CategoryName { get; set; }
        DateTime? UpdatedAtUtc { get; set; }
    }
}
