using System;
using System.Collections.Generic;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>GET api/user/order-form/options: the lists and defaults for a new order form.</summary>
    public class OrderFormOptions : IOrderFormOptions
    {
        public decimal DefaultGstPercent { get; set; } = 18;
        public int MaxFreeMonths { get; set; } = 12;
        public decimal MaxDiscountPercent { get; set; } = 100;
        public int MaxBackdateDays { get; set; } = 365;
        public List<MasterOption> BillingFrequencies { get; set; } = new List<MasterOption>();
        /// <summary>The "Paid months" drop-down (Admin > Settings > Lists): Code = number of months, Name = what it shows.</summary>
        public List<MasterOption> PaidMonths { get; set; } = new List<MasterOption>();
        public List<MasterOption> BillingMethods { get; set; } = new List<MasterOption>();
        public List<MasterOption> PaymentMethods { get; set; } = new List<MasterOption>();
        public List<MasterOption> PaymentTerms { get; set; } = new List<MasterOption>();
        public List<MasterOption> Currencies { get; set; } = new List<MasterOption>();
        /// <summary>Tracking statuses (DDL 036): Draft, Sent to DocuSign, Signed, Cancelled (Cancelled cancels the sale).</summary>
        public List<TrackingStatusOption> TrackingStatuses { get; set; } = new List<TrackingStatusOption>();
        /// <summary>Standard wording (placeholders {freeMonths} and {gstPercent} are filled in by the form).</summary>
        public OrderWording Wording { get; set; } = new OrderWording();
    }
}
