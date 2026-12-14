using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models.HttpPost
{
    /// <summary>Body of POST api/user/customers.</summary>
    public class HttpCustomerPostParams : SageCommonLib.Models.CompanyDetailsInput, IHttpCustomerPostParams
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
}
