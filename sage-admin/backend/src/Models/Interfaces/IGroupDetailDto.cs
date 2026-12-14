using System.Collections.Generic;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.GroupDetailDto"/>.</summary>
    public interface IGroupDetailDto : IGroupDto
    {
        List<GroupMatrixModule> Modules { get; set; }
    }
}
