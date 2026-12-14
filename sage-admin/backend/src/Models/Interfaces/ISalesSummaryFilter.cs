using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;
using SageCommonLib.Models.Paging;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.Filter.SalesSummaryFilter"/>.</summary>
    public interface ISalesSummaryFilter
    {
        string GroupBy { get; set; }
        DateOnly? SoldFrom { get; set; }
        DateOnly? SoldTo { get; set; }
    }
}
