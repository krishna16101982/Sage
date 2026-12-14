using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models.HttpPost
{
    /// <summary>Body of POST api/user/sales/{id}/cancel (managers) and POST api/user/sales/{id}/cancel-request (sales persons).</summary>
    public class HttpSaleCancelParams : IHttpSaleCancelParams
    {
        public string Reason { get; set; } = string.Empty;
    }
}
