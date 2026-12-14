using System;
using SageCommonLib.Models.Paging;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models.Filter
{
    /// <summary>Query string of GET api/admin/sales/summary.</summary>
    public class SalesSummaryFilter : ISalesSummaryFilter
    {
        /// <summary>"seller" (default) or "manager".</summary>
        public string GroupBy { get; set; }
        public DateOnly? SoldFrom { get; set; }
        public DateOnly? SoldTo { get; set; }
    }
}
