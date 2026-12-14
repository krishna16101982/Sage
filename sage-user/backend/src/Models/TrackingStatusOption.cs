using System;
using System.Collections.Generic;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>One tracking status of an order form. Code: DRAFT, SENT_DOCUSIGN, SIGNED or CANCELLED.</summary>
    public class TrackingStatusOption : ITrackingStatusOption
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }
}
