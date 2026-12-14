using System;
using System.Collections.Generic;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>Company rules for recording a sale (Admin Panel > Settings).</summary>
    public class SalesRules : ISalesRules
    {
        /// <summary>Largest discount allowed, in % of the list amount (100 = no limit).</summary>
        public decimal MaxDiscountPercent { get; set; } = 100;
        /// <summary>How many days in the past a start date may be.</summary>
        public int MaxBackdateDays { get; set; } = 365;
        public string SaleNumberPrefix { get; set; } = "S";
    }
}
