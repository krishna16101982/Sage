using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models.Filter
{
    /// <summary>Query string of GET api/user/customers.</summary>
    public class CustomerFilter : HttpPaging, ICustomerFilter
    {
        public string Search { get; set; }
    }
}
