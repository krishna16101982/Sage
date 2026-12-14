using System;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>One city of a state (dbo.Cities, DDL 059).</summary>
    public class CityDto : ICityDto
    {
        public int Id { get; set; }
        public int StateId { get; set; }
        public string StateName { get; set; } = string.Empty;
        /// <summary>A city of a state that is off is not offered either.</summary>
        public bool StateIsActive { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        /// <summary>Companies whose saved state and city are these names.</summary>
        public int UsedBy { get; set; }
        public DateTime? UpdatedAtUtc { get; set; }
    }
}
