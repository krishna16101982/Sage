using System;
using SageCommonLib.Models.Paging;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>A page of sales plus totals of every matching ACTIVE sale.</summary>
    public class AdminSalesPage : PagedResult<AdminSaleDto>, IAdminSalesPage
    {
        public decimal TotalSaleAmount { get; set; }
        public decimal TotalMargin { get; set; }
    }
}
