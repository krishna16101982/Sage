using System.Collections.Generic;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.HttpPost.HttpPlanSeatPricesPutParams"/>.</summary>
    public interface IHttpPlanSeatPricesPutParams
    {
        List<HttpSeatPriceRange> Ranges { get; set; }
    }
}
