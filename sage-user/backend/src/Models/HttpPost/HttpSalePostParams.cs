using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models.HttpPost
{
    /// <summary>
    /// Body of POST api/user/sales. Price and cost are NOT accepted: the server takes them from the price list.
    /// Give either SaleAmount or DiscountAmount; the other is calculated. Duration and renewal date default from the plan.
    /// </summary>
    public class HttpSalePostParams : IHttpSalePostParams
    {
        public Guid? CustomerId { get; set; }
        public long PlanId { get; set; }
        public int Quantity { get; set; } = 1;
        public decimal? SaleAmount { get; set; }
        public decimal? DiscountAmount { get; set; }
        public string DurationUnit { get; set; }
        public int? DurationCount { get; set; }
        public DateOnly? StartDate { get; set; }
        public DateOnly? RenewalDate { get; set; }
        public string Notes { get; set; }
    }
}
