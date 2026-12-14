using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.HttpPost.HttpSalesUserPutParams"/>.</summary>
    public interface IHttpSalesUserPutParams
    {
        string FirstName { get; set; }
        string LastName { get; set; }
        string Email { get; set; }
        string MobileNumber { get; set; }
        string Role { get; set; }
        Guid? ManagerId { get; set; }
    }
}
