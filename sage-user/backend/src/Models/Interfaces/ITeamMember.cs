using System.Collections.Generic;
using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.TeamMember"/>.</summary>
    public interface ITeamMember
    {
        Guid Id { get; set; }
        string Name { get; set; }
        string Username { get; set; }
        string Status { get; set; }
        bool CanRequestCancellation { get; set; }
        int PendingRequests { get; set; }
    }
}
