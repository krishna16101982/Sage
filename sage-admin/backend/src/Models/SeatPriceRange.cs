using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>One seat range of a plan for one financial year. Price and Cost are per seat for one plan term.</summary>
    public class SeatPriceRange : ISeatPriceRange
    {
        public int MinSeats { get; set; }
        /// <summary>Null = "and above".</summary>
        public int? MaxSeats { get; set; }
        public decimal Price { get; set; }
        /// <summary>Null = the plan's own cost.</summary>
        public decimal? Cost { get; set; }
    }
}
