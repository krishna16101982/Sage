using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.HttpPost.HttpI2k2CompanyPostParams"/>.</summary>
    public interface IHttpI2k2CompanyPostParams
    {
        string Name { get; set; }
        string ContactPerson { get; set; }
        string Email { get; set; }
        string Phone { get; set; }
        string Address { get; set; }
        string City { get; set; }
        string State { get; set; }
        string Country { get; set; }
    }
}
