using System;
using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models.HttpPost
{
    /// <summary>POST / PUT api/admin/lead-lists: one value of a lead list.</summary>
    public class HttpLeadListValuePostParams : IHttpLeadListValuePostParams
    {
        /// <summary>Product, Source or BillingCycle.</summary>
        public string List { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
        /// <summary>Products only: the product category (null = none).</summary>
        public long? CategoryId { get; set; }
    }
}
