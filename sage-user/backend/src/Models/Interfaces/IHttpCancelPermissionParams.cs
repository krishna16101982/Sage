using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.HttpPost.HttpCancelPermissionParams"/>.</summary>
    public interface IHttpCancelPermissionParams
    {
        bool CanRequestCancellation { get; set; }
    }
}
