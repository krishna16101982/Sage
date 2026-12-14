using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.HttpPost.HttpSalesUserPasswordParams"/>.</summary>
    public interface IHttpSalesUserPasswordParams
    {
        string NewPassword { get; set; }
        string ConfirmPassword { get; set; }
    }
}
