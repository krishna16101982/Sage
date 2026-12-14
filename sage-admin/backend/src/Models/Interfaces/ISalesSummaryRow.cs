using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;
using SageCommonLib.Models.Paging;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.SalesSummaryRow"/>.</summary>
    public interface ISalesSummaryRow
    {
        Guid Id { get; set; }
        string Name { get; set; }
        string Username { get; set; }
        string Role { get; set; }
        string ManagerName { get; set; }
        int TeamSize { get; set; }
        int SaleCount { get; set; }
        int CancelledCount { get; set; }
        int Quantity { get; set; }
        decimal ListAmount { get; set; }
        decimal DiscountAmount { get; set; }
        decimal SaleAmount { get; set; }
        decimal CostAmount { get; set; }
        decimal Margin { get; set; }
    }
}
