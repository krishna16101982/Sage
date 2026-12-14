using System.Collections.Generic;
using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.CatalogSeatPrice"/>.</summary>
    public interface ICatalogSeatPrice
    {
        int MinSeats { get; set; }
        int? MaxSeats { get; set; }
        decimal Price { get; set; }
        decimal Cost { get; set; }
    }
}
