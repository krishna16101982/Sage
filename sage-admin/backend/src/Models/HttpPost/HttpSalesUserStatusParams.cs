using System;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models.HttpPost
{
    public class HttpSalesUserStatusParams : IHttpSalesUserStatusParams
    {
        /// <summary>Active or Inactive.</summary>
        public string Status { get; set; } = string.Empty;
    }
}
