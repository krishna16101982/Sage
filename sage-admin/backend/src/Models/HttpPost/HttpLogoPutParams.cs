using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models.HttpPost
{
    /// <summary>PUT a logo: a PNG file as base64 (at most 1 MB).</summary>
    public class HttpLogoPutParams : IHttpLogoPutParams
    {
        public string Data { get; set; } = string.Empty;
    }
}
