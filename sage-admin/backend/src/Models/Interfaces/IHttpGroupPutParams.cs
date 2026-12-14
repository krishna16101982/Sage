using System.Collections.Generic;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.HttpPost.HttpGroupPutParams"/>.</summary>
    public interface IHttpGroupPutParams
    {
        string Name { get; set; }
        string Description { get; set; }
        string Status { get; set; }
    }
}
