using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;
using SageCommonLib.Models.Paging;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.AdminSalesPage"/>.</summary>
    public interface IAdminSalesPage
    {
        decimal TotalSaleAmount { get; set; }
        decimal TotalMargin { get; set; }
    }
}
