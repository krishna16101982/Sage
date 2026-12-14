using System;
using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>User info returned to the frontend. Permissions come from SQL (never hardcoded in the UI).</summary>
    public class CurrentUserResponse : ICurrentUserResponse
    {
        public Guid Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public bool IsSuperAdmin { get; set; }
        public bool MustChangePassword { get; set; }
        public List<string> Permissions { get; set; } = new List<string>();
        public List<ModuleItem> Modules { get; set; } = new List<ModuleItem>();
        /// <summary>The sidebar, from dbo.Modules: active modules with a MenuPath whose Code.View the user holds, by SortOrder.</summary>
        public List<MenuItem> Menu { get; set; } = new List<MenuItem>();
    }
}
