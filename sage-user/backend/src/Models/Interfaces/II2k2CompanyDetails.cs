using System.Collections.Generic;
using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.I2k2CompanyDetails"/>.</summary>
    public interface II2k2CompanyDetails
    {
        long I2k2CompanyId { get; set; }
        string CompanyName { get; set; }
        string ContactName { get; set; }
        string Email { get; set; }
        string Phone { get; set; }
        string Address { get; set; }
        string City { get; set; }
        string State { get; set; }
        string Country { get; set; }
        Guid? SageId { get; set; }
        bool FromSage { get; set; }
    }
}
