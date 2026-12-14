using System;
using SageCommonLib.Models.Paging;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models.Filter
{
    /// <summary>Query string of GET api/admin/customers.</summary>
    public class CustomerFilter : HttpPaging, ICustomerFilter
    {
        public string Search { get; set; }
    }
}
