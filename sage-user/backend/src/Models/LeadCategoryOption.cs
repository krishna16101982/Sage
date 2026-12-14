using System;
using System.Collections.Generic;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>A product category for the lead form's Category drop-down (it filters the products).</summary>
    public class LeadCategoryOption : ILeadCategoryOption
    {
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}
