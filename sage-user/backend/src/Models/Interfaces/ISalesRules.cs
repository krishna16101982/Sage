using System.Collections.Generic;
using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.SalesRules"/>.</summary>
    public interface ISalesRules
    {
        decimal MaxDiscountPercent { get; set; }
        int MaxBackdateDays { get; set; }
        string SaleNumberPrefix { get; set; }
    }
}
