using System;
using SageCommonLib.Models.Paging;

namespace SageUserApi.Models.HttpPost
{
    /// <summary>
    /// Body of POST api/user/customers/i2k2/{id} from the lead form: the company's details as entered, saved on the Sage
    /// company of that i2k2 company (the old ones are kept in dbo.CustomerDetailHistory). Empty = keep what is saved.
    /// No body (the order form): the Sage company as it is, or added from i2k2's details.
    /// </summary>
    public class HttpI2k2CompanyPostParams
    {
        public string Name { get; set; }
        public string ContactPerson { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string Country { get; set; }
    }

    /// <summary>Body of POST api/user/customers.</summary>
    public class HttpCustomerPostParams : SageCommonLib.Models.CompanyDetailsInput
    {
        public string Name { get; set; } = string.Empty;
        public string ContactPerson { get; set; }
        public string ContactDesignation { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string Gstin { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string Country { get; set; }

        // Add company with i2k2 sign-in (AuthSettings:LoginSource = CompanyApi): the values chosen from the i2k2 lists, by
        // their i2k2 ids. The server looks up their names itself; State, City, IndustryId, BusinessTypeId and
        // CustomerTypeId are then taken from these, not from the fields above.
        public string I2k2StateId { get; set; }
        public string I2k2CityId { get; set; }
        public string I2k2IndustryId { get; set; }
        public string I2k2BusinessTypeId { get; set; }
        public string I2k2CustomerTypeId { get; set; }     
    }

    /// <summary>
    /// Body of POST api/user/sales. Price and cost are NOT accepted: the server takes them from the price list.
    /// Give either SaleAmount or DiscountAmount; the other is calculated. Duration and renewal date default from the plan.
    /// </summary>
    public class HttpSalePostParams
    {
        public Guid? CustomerId { get; set; }
        public long PlanId { get; set; }
        public int Quantity { get; set; } = 1;
        public decimal? SaleAmount { get; set; }
        public decimal? DiscountAmount { get; set; }
        public string DurationUnit { get; set; }
        public int? DurationCount { get; set; }
        public DateOnly? StartDate { get; set; }
        public DateOnly? RenewalDate { get; set; }
        public string Notes { get; set; }
    }

    /// <summary>Body of POST api/user/sales/{id}/cancel (managers) and POST api/user/sales/{id}/cancel-request (sales persons).</summary>
    public class HttpSaleCancelParams
    {
        public string Reason { get; set; } = string.Empty;
    }

    /// <summary>Body of POST api/user/sales/cancel-requests/{id}/approve and /reject (optional note to the sales person).</summary>
    public class HttpCancelDecisionParams
    {
        public string Note { get; set; }
    }

    /// <summary>Body of PUT api/user/sales/team-members/{id}/cancel-permission.</summary>
    public class HttpCancelPermissionParams
    {
        public bool CanRequestCancellation { get; set; }
    }
}

namespace SageUserApi.Models.Filter
{
    /// <summary>Query string of GET api/user/customers.</summary>
    public class CustomerFilter : HttpPaging
    {
        public string Search { get; set; }
    }

    /// <summary>Query string of GET api/user/sales.</summary>
    public class SaleFilter : HttpPaging
    {
        /// <summary>"mine" (default) or "team" (sales managers only).</summary>
        public string Scope { get; set; }
        /// <summary>Team scope only: one team member's sales.</summary>
        public Guid? SellerId { get; set; }
        public string Search { get; set; }
        /// <summary>Active or Cancelled; anything else means both.</summary>
        public string Status { get; set; }
        public DateOnly? SoldFrom { get; set; }
        public DateOnly? SoldTo { get; set; }
        /// <summary>true: quotations (Quotations page) instead of orders; QuoteStatus Pending / Approved / Rejected narrows them.</summary>
        public bool Quotes { get; set; }
        public string QuoteStatus { get; set; }
    }

    /// <summary>PUT api/user/quotations/{id}/status: Approved or Rejected, with an optional comment.</summary>
    public class HttpQuotationStatusParams
    {
        public string Status { get; set; }
        public string Comment { get; set; }
    }

    /// <summary>POST api/user/quotations/{id}/comments.</summary>
    public class HttpQuotationCommentParams
    {
        public string Comment { get; set; }
    }
}
