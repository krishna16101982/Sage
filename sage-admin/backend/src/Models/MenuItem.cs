using System;
using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>One sidebar entry: a module with a menu link that the user may view.</summary>
    public class MenuItem : IMenuItem
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; }
        public string Path { get; set; } = string.Empty;
    }
}
