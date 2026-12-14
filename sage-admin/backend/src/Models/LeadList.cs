using System;
using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>A lead list with its values in order.</summary>
    public class LeadList : ILeadList
    {
        public string List { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public List<LeadListValueDto> Values { get; set; } = new List<LeadListValueDto>();
        /// <summary>Products only: the product categories to choose from (null for the other lists).</summary>
        public List<LeadListCategory> Categories { get; set; }
    }
}
