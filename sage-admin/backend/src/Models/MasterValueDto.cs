using System;
using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>One value of an order-form list (dbo.MasterValues).</summary>
    public class MasterValueDto : IMasterValueDto
    {
        public int Id { get; set; }
        /// <summary>BillingFrequency, BillingMethod, PaymentMethod, PaymentTerm or Currency.</summary>
        public string MasterType { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int SortOrder { get; set; }
        public bool IsDefault { get; set; }
        public bool IsActive { get; set; }
        /// <summary>Orders that use this value (a value in use can be turned off, not removed).</summary>
        public int UsedBy { get; set; }
        public DateTime? UpdatedAtUtc { get; set; }
    }
}
