using System.Collections.Generic;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.HttpPost.HttpProductPlanPutParams"/>.</summary>
    public interface IHttpProductPlanPutParams : IHttpProductPlanPostParams
    {
        bool IsActive { get; set; }
    }
}
