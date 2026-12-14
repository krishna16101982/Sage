using System.Collections.Generic;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.PlanSeatPriceYear"/>.</summary>
    public interface IPlanSeatPriceYear
    {
        int FiscalYear { get; set; }
        List<SeatPriceRange> Ranges { get; set; }
    }
}
