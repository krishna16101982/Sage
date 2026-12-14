using SageCommonLib.Models.Paging;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models.Filter
{
    /// <summary>Query-string filter for GET api/admin/groups (paging and sorting come from HttpPaging).</summary>
    public class GroupFilter : HttpPaging, IGroupFilter
    {
        public string Search { get; set; }
        /// <summary>Active or Inactive; anything else means no filter.</summary>
        public string Status { get; set; }
    }
}
