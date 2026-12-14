using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.HttpPost.HttpCustomerPostParams"/>.</summary>
    public interface IHttpCustomerPostParams
    {
        string Name { get; set; }
        string ContactPerson { get; set; }
        string ContactDesignation { get; set; }
        string Email { get; set; }
        string Phone { get; set; }
        string Gstin { get; set; }
        string Address { get; set; }
        string City { get; set; }
        string State { get; set; }
        string Country { get; set; }
        string I2k2StateId { get; set; }
        string I2k2CityId { get; set; }
        string I2k2IndustryId { get; set; }
        string I2k2BusinessTypeId { get; set; }
        string I2k2CustomerTypeId { get; set; }
    }
}
