using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models.Filter
{
    /// <summary>PUT api/user/quotations/{id}/status: Approved or Rejected, with an optional comment.</summary>
    public class HttpQuotationStatusParams : IHttpQuotationStatusParams
    {
        public string Status { get; set; }
        public string Comment { get; set; }
    }
}
