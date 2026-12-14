using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.HttpPost.HttpSalesUserStatusParams"/>.</summary>
    public interface IHttpSalesUserStatusParams
    {
        string Status { get; set; }
    }
}
