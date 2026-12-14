using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models.HttpPost
{
    public class HttpProductPlanPutParams : HttpProductPlanPostParams, IHttpProductPlanPutParams
    {
        public bool IsActive { get; set; } = true;
    }
}
