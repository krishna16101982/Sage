using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models.HttpPost
{
    /// <summary>
    /// Body of POST api/user/customers/i2k2/{id} from the lead form: the company's details as entered, saved on the Sage
    /// company of that i2k2 company (the old ones are kept in dbo.CustomerDetailHistory). Empty = keep what is saved.
    /// No body (the order form): the Sage company as it is, or added from i2k2's details.
    /// </summary>
    public class HttpI2k2CompanyPostParams : IHttpI2k2CompanyPostParams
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
}
