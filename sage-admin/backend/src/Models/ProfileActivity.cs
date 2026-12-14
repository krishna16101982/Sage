using System;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    public class ProfileActivity : IProfileActivity
    {
        public long Id { get; set; }
        public string Action { get; set; } = string.Empty;
        public string EntityType { get; set; } = string.Empty;
        public string EntityId { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }
}
