using System;
using System.Collections.Generic;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>GET api/user/customers/i2k2/{id}: one i2k2 company's details, to fill the form (null = i2k2 sent nothing usable).</summary>
    public class I2k2CompanyDetails : II2k2CompanyDetails
    {
        public long I2k2CompanyId { get; set; }
        public string CompanyName { get; set; }
        /// <summary>The contact person (i2k2's client_name).</summary>
        public string ContactName { get; set; }
        /// <summary>Only a valid email.</summary>
        public string Email { get; set; }
        /// <summary>10 digits, or null when i2k2's number is not a phone number.</summary>
        public string Phone { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string Country { get; set; }
        /// <summary>The Sage company already linked to it, if any.</summary>
        public Guid? SageId { get; set; }
        /// <summary>True: the details saved in Sage (the company is already there); false: i2k2's.</summary>
        public bool FromSage { get; set; }
    }
}
