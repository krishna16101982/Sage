using System;
using System.Collections.Generic;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>A sales person in the signed-in manager's team (for the Team sales filter).</summary>
    public class TeamMember : ITeamMember
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        /// <summary>May ask for their sales to be cancelled (the manager approves or rejects).</summary>
        public bool CanRequestCancellation { get; set; }
        /// <summary>Requests from this person waiting for the manager.</summary>
        public int PendingRequests { get; set; }
    }
}
