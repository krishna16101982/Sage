using System;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.HttpPost.HttpOrderTrackingParams"/>.</summary>
    public interface IHttpOrderTrackingParams
    {
        int TrackingStatusId { get; set; }
        string Reason { get; set; }
    }
}
