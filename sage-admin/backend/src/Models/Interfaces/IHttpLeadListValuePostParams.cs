using System.Collections.Generic;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.HttpPost.HttpLeadListValuePostParams"/>.</summary>
    public interface IHttpLeadListValuePostParams
    {
        string List { get; set; }
        string Name { get; set; }
        int SortOrder { get; set; }
        bool IsActive { get; set; }
        long? CategoryId { get; set; }
    }
}
