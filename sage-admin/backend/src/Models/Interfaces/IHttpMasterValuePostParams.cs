using System.Collections.Generic;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.HttpPost.HttpMasterValuePostParams"/>.</summary>
    public interface IHttpMasterValuePostParams
    {
        string MasterType { get; set; }
        string Code { get; set; }
        string Name { get; set; }
        int SortOrder { get; set; }
        bool IsDefault { get; set; }
        bool IsActive { get; set; }
    }
}
