using System.Collections.Generic;
using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.SalesPage"/>.</summary>
    public interface ISalesPage
    {
        decimal TotalSaleAmount { get; set; }
        decimal TotalMargin { get; set; }
    }
}
