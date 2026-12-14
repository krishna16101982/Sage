using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.HttpPost.HttpSalesUserPostParams"/>.</summary>
    public interface IHttpSalesUserPostParams
    {
        string FirstName { get; set; }
        string LastName { get; set; }
        string Username { get; set; }
        string Email { get; set; }
        string MobileNumber { get; set; }
        string Role { get; set; }
        Guid? ManagerId { get; set; }
        string Password { get; set; }
        string ConfirmPassword { get; set; }
    }
}
