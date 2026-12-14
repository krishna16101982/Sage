using System.Collections.Generic;
using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.CustomerDto"/>.</summary>
    public interface ICustomerDto
    {
        Guid Id { get; set; }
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
        DateTime CreatedAtUtc { get; set; }
        string CreatedByName { get; set; }
        int SaleCount { get; set; }
    }
}
