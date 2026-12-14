using System;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>One state or union territory (dbo.States, DDL 059).</summary>
    public class StateDto : IStateDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int SortOrder { get; set; }
        public bool IsActive { get; set; }
        /// <summary>Its cities, on and off.</summary>
        public int CityCount { get; set; }
        public int ActiveCityCount { get; set; }
        /// <summary>Companies whose saved state is this name.</summary>
        public int UsedBy { get; set; }
        public DateTime? UpdatedAtUtc { get; set; }
    }
}
