using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models.Filter
{
    /// <summary>POST api/user/quotations/{id}/comments.</summary>
    public class HttpQuotationCommentParams : IHttpQuotationCommentParams
    {
        public string Comment { get; set; }
    }
}
