using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models.HttpPost
{
    /// <summary>PUT a product's order form wording: section key -> text (empty = use the general text).</summary>
    public class HttpProductWordingParams : IHttpProductWordingParams
    {
        public Dictionary<string, string> Values { get; set; } = new Dictionary<string, string>();
    }
}
