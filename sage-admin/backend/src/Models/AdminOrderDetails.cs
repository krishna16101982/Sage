using System;
using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>Order-form details saved on a sale (null for a sale from the simple page).</summary>
    public class AdminOrderDetails : IAdminOrderDetails
    {
        public int FreeMonths { get; set; }
        public string BillingFrequency { get; set; }
        public string BillingMethod { get; set; }
        public string PaymentMethod { get; set; }
        public string PaymentTerm { get; set; }
        public string Currency { get; set; }
        public string PrimaryContactName { get; set; }
        public string PrimaryContactDesignation { get; set; }
        public string PrimaryContactEmail { get; set; }
        public string PrimaryContactPhone { get; set; }
        public string BillingContactName { get; set; }
        public string BillingContactDesignation { get; set; }
        public string BillingContactEmail { get; set; }
        public string BillingContactPhone { get; set; }
        public string BillToAddress { get; set; }
        /// <summary>The order form's wording sections as saved (JSON object), or null.</summary>
        public System.Text.Json.JsonElement? Wording { get; set; }
        /// <summary>Seat-priced plans: the financial year (2027 = FY27) and seat range ("10-19", "50000+") the price came from.</summary>
        public int? PriceFiscalYear { get; set; }
        public string PriceSeatRange { get; set; }
    }
}
