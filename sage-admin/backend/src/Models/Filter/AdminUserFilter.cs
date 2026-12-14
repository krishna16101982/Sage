using System;
using SageCommonLib.Models.Paging;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models.Filter
{
    /// <summary>Query-string filter for GET api/admin/users (paging and sorting come from HttpPaging).</summary>
    public class AdminUserFilter : HttpPaging, IAdminUserFilter
    {
        public string Search { get; set; }
        /// <summary>Active, Inactive or Locked; anything else means no filter.</summary>
        public string Status { get; set; }
        /// <summary>Only members of this group.</summary>
        public Guid? GroupId { get; set; }
    }
}
