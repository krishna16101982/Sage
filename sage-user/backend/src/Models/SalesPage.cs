using System;
using System.Collections.Generic;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>A page of sales plus totals of the matching active sales.</summary>
    public class SalesPage : PagedResult<SaleDto>, ISalesPage
    {
        public decimal TotalSaleAmount { get; set; }
        public decimal TotalMargin { get; set; }
    }
}
