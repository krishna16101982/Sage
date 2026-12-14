using System.Collections.Generic;
using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.I2k2CompanyMatch"/>.</summary>
    public interface II2k2CompanyMatch
    {
        long I2k2CompanyId { get; set; }
        string Name { get; set; }
        string ContactName { get; set; }
        Guid? SageId { get; set; }
    }
}
