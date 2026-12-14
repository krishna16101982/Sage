using System.Collections.Generic;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.AdminOrderDetails"/>.</summary>
    public interface IAdminOrderDetails
    {
        int FreeMonths { get; set; }
        string BillingFrequency { get; set; }
        string BillingMethod { get; set; }
        string PaymentMethod { get; set; }
        string PaymentTerm { get; set; }
        string Currency { get; set; }
        string PrimaryContactName { get; set; }
        string PrimaryContactDesignation { get; set; }
        string PrimaryContactEmail { get; set; }
        string PrimaryContactPhone { get; set; }
        string BillingContactName { get; set; }
        string BillingContactDesignation { get; set; }
        string BillingContactEmail { get; set; }
        string BillingContactPhone { get; set; }
        string BillToAddress { get; set; }
        System.Text.Json.JsonElement? Wording { get; set; }
        int? PriceFiscalYear { get; set; }
        string PriceSeatRange { get; set; }
    }
}
