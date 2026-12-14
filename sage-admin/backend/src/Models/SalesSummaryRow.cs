using System;
using SageCommonLib.Models.Paging;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>Totals for one sales person, or for one manager and their team.</summary>
    public class SalesSummaryRow : ISalesSummaryRow
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string ManagerName { get; set; }
        public int TeamSize { get; set; }
        public int SaleCount { get; set; }
        public int CancelledCount { get; set; }
        public int Quantity { get; set; }
        public decimal ListAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal SaleAmount { get; set; }
        public decimal CostAmount { get; set; }
        public decimal Margin { get; set; }
    }
}
