using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.HttpPost.HttpSalePostParams"/>.</summary>
    public interface IHttpSalePostParams
    {
        Guid? CustomerId { get; set; }
        long PlanId { get; set; }
        int Quantity { get; set; }
        decimal? SaleAmount { get; set; }
        decimal? DiscountAmount { get; set; }
        string DurationUnit { get; set; }
        int? DurationCount { get; set; }
        DateOnly? StartDate { get; set; }
        DateOnly? RenewalDate { get; set; }
        string Notes { get; set; }
    }
}
