using System.Collections.Generic;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.CurrentUserResponse"/>.</summary>
    public interface ICurrentUserResponse
    {
        Guid Id { get; set; }
        string Username { get; set; }
        string Email { get; set; }
        string FirstName { get; set; }
        string LastName { get; set; }
        bool IsSuperAdmin { get; set; }
        bool MustChangePassword { get; set; }
        List<string> Permissions { get; set; }
        List<ModuleItem> Modules { get; set; }
        List<MenuItem> Menu { get; set; }
    }
}
