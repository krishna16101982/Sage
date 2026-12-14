using System.Collections.Generic;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.AdminLeadOption"/>.</summary>
    public interface IAdminLeadOption
    {
        string Id { get; set; }
        string Name { get; set; }
        bool IsActive { get; set; }
    }
}
