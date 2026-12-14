using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models.HttpPost
{
    /// <summary>Body of PUT api/user/sales/team-members/{id}/cancel-permission.</summary>
    public class HttpCancelPermissionParams : IHttpCancelPermissionParams
    {
        public bool CanRequestCancellation { get; set; }
    }
}
