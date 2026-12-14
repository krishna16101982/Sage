using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models.HttpPost
{
    public class HttpSeatPriceRange : IHttpSeatPriceRange
    {
        public int? MinSeats { get; set; }
        /// <summary>Blank = "and above" (last range only).</summary>
        public int? MaxSeats { get; set; }
        /// <summary>Per seat, INR, at most 2 decimals.</summary>
        public decimal? Price { get; set; }
        /// <summary>Optional; blank = the plan's own cost.</summary>
        public decimal? Cost { get; set; }
    }
}
