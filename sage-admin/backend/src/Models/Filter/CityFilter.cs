using SageCommonLib.Models.Paging;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models.Filter
{
    /// <summary>Query-string filter for GET api/admin/places/cities (paging comes from HttpPaging; always by state, then name).</summary>
    public class CityFilter : HttpPaging, ICityFilter
    {
        public int? StateId { get; set; }
        public string Search { get; set; }
        /// <summary>Active or Inactive; anything else means no filter.</summary>
        public string Status { get; set; }
    }
}
