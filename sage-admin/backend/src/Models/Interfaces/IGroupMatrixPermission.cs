using System.Collections.Generic;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.GroupMatrixPermission"/>.</summary>
    public interface IGroupMatrixPermission
    {
        long Id { get; set; }
        string Code { get; set; }
        string Action { get; set; }
        string Name { get; set; }
        string Description { get; set; }
        bool IsActive { get; set; }
        bool Assigned { get; set; }
    }
}
