using System.Collections.Generic;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.GroupMatrixModule"/>.</summary>
    public interface IGroupMatrixModule
    {
        long Id { get; set; }
        string Code { get; set; }
        string Name { get; set; }
        string Category { get; set; }
        bool IsActive { get; set; }
        List<GroupMatrixPermission> Permissions { get; set; }
    }
}
