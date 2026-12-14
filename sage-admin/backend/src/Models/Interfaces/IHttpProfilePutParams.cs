using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.HttpPost.HttpProfilePutParams"/>.</summary>
    public interface IHttpProfilePutParams
    {
        string FirstName { get; set; }
        string LastName { get; set; }
        string MobileNumber { get; set; }
    }
}
