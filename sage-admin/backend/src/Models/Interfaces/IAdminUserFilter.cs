using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;
using SageCommonLib.Models.Paging;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.Filter.AdminUserFilter"/>.</summary>
    public interface IAdminUserFilter
    {
        string Search { get; set; }
        string Status { get; set; }
        Guid? GroupId { get; set; }
    }
}
