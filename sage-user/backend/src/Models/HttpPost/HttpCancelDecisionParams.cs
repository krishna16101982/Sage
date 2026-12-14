using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models.HttpPost
{
    /// <summary>Body of POST api/user/sales/cancel-requests/{id}/approve and /reject (optional note to the sales person).</summary>
    public class HttpCancelDecisionParams : IHttpCancelDecisionParams
    {
        public string Note { get; set; }
    }
}
