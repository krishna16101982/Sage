using System.Collections.Generic;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.HttpPost.HttpGroupPostParams"/>.</summary>
    public interface IHttpGroupPostParams
    {
        string Code { get; set; }
        string Name { get; set; }
        string Description { get; set; }
    }
}
