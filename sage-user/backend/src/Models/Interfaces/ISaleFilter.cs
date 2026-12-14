using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.Filter.SaleFilter"/>.</summary>
    public interface ISaleFilter
    {
        string Scope { get; set; }
        Guid? SellerId { get; set; }
        string Search { get; set; }
        string Status { get; set; }
        DateOnly? SoldFrom { get; set; }
        DateOnly? SoldTo { get; set; }
        bool Quotes { get; set; }
        string QuoteStatus { get; set; }
    }
}
