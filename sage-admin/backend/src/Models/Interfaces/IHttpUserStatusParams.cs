using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.HttpPost.HttpUserStatusParams"/>.</summary>
    public interface IHttpUserStatusParams
    {
        string Status { get; set; }
    }
}
