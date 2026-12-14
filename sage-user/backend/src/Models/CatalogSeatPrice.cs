using System;
using System.Collections.Generic;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>One seat range of a plan. Price and Cost are per seat for one plan term (Cost already falls back to the plan's).</summary>
    public class CatalogSeatPrice : ICatalogSeatPrice
    {
        public int MinSeats { get; set; }
        /// <summary>Null = "and above".</summary>
        public int? MaxSeats { get; set; }
        public decimal Price { get; set; }
        public decimal Cost { get; set; }
    }
}
