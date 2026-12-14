using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>A plan's seat ranges for one Indian financial year (2027 = FY27 = Apr 2026 to Mar 2027).</summary>
    public class PlanSeatPriceYear : IPlanSeatPriceYear
    {
        public int FiscalYear { get; set; }
        public List<SeatPriceRange> Ranges { get; set; } = new List<SeatPriceRange>();
    }
}
