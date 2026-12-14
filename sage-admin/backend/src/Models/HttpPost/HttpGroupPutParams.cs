using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models.HttpPost
{
    public class HttpGroupPutParams : IHttpGroupPutParams
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; }
        /// <summary>Active or Inactive.</summary>
        public string Status { get; set; } = "Active";
    }
}
