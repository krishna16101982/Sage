using System;
using SageUserApi.Models;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models.HttpPost
{
    /// <summary>Body of PUT api/user/order-form/{saleId}/tracking (the Order forms list).</summary>
    public class HttpOrderTrackingParams : IHttpOrderTrackingParams
    {
        public int TrackingStatusId { get; set; }
        /// <summary>Needed for Cancelled.</summary>
        public string Reason { get; set; }
    }
}
