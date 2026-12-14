using System;
using SageCommonLib.Models.Paging;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>A customer (shared by the User Panel and the Admin Panel), with the company page's extra fields.</summary>
    public class CustomerDto : SageCommonLib.Models.CompanyDetailsView, ICustomerDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string ContactPerson { get; set; }
        public string ContactDesignation { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string Gstin { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string Country { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; }
        /// <summary>The sales person, or the admin user followed by "(Admin)".</summary>
        public string CreatedByName { get; set; }
        /// <summary>Active sales to this customer.</summary>
        public int SaleCount { get; set; }
    }
}
