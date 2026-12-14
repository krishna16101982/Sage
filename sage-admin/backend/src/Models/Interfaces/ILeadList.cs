using System.Collections.Generic;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.LeadList"/>.</summary>
    public interface ILeadList
    {
        string List { get; set; }
        string Label { get; set; }
        List<LeadListValueDto> Values { get; set; }
        List<LeadListCategory> Categories { get; set; }
    }
}
