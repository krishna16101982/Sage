using System.Collections.Generic;
using System;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.OrderFormOptions"/>.</summary>
    public interface IOrderFormOptions
    {
        decimal DefaultGstPercent { get; set; }
        int MaxFreeMonths { get; set; }
        decimal MaxDiscountPercent { get; set; }
        int MaxBackdateDays { get; set; }
        List<MasterOption> BillingFrequencies { get; set; }
        List<MasterOption> PaidMonths { get; set; }
        List<MasterOption> BillingMethods { get; set; }
        List<MasterOption> PaymentMethods { get; set; }
        List<MasterOption> PaymentTerms { get; set; }
        List<MasterOption> Currencies { get; set; }
        List<TrackingStatusOption> TrackingStatuses { get; set; }
        OrderWording Wording { get; set; }
    }
}
