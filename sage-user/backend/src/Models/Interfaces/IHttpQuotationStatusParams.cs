using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.Filter.HttpQuotationStatusParams"/>.</summary>
    public interface IHttpQuotationStatusParams
    {
        string Status { get; set; }
        string Comment { get; set; }
    }
}
