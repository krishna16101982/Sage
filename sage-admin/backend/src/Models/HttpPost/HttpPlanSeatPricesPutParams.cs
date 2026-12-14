using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models.HttpPost
{
    /// <summary>All seat ranges of a plan for one financial year. An empty list removes that year.</summary>
    public class HttpPlanSeatPricesPutParams : IHttpPlanSeatPricesPutParams
    {
        public List<HttpSeatPriceRange> Ranges { get; set; } = new List<HttpSeatPriceRange>();
    }
}
