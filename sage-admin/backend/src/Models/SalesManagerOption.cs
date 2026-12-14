using System;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>An active sales manager, for the manager drop-down.</summary>
    public class SalesManagerOption : ISalesManagerOption
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public int TeamSize { get; set; }
    }
}
