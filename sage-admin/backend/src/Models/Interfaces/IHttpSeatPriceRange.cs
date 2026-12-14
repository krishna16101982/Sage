using System.Collections.Generic;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.HttpPost.HttpSeatPriceRange"/>.</summary>
    public interface IHttpSeatPriceRange
    {
        int? MinSeats { get; set; }
        int? MaxSeats { get; set; }
        decimal? Price { get; set; }
        decimal? Cost { get; set; }
    }
}
