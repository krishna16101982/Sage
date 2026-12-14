using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;
using SageCommonLib.Models.Paging;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.Filter.SalesUserFilter"/>.</summary>
    public interface ISalesUserFilter
    {
        string Search { get; set; }
        string Role { get; set; }
        string Status { get; set; }
        Guid? ManagerId { get; set; }
    }
}
