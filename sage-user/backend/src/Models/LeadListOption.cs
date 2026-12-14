using System;
using System.Collections.Generic;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>A value of an Admin-managed lead list (product, source, billing cycle).</summary>
    public class LeadListOption : ILeadListOption
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        /// <summary>Products: the product category (DDL 055); null = none (listed under every category).</summary>
        public long? CategoryId { get; set; }
    }
}
