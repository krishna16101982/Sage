using System;
using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>A value of one of the lead filters.</summary>
    public class AdminLeadOption : IAdminLeadOption
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        /// <summary>Sales users: not active any more (still listed, for old leads).</summary>
        public bool IsActive { get; set; } = true;
    }
}
