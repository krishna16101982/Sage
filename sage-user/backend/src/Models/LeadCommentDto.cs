using System;
using System.Collections.Generic;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>A comment on a lead (lead details page > Comments).</summary>
    public class LeadCommentDto : ILeadCommentDto
    {
        public long Id { get; set; }
        public string Comment { get; set; } = string.Empty;
        public Guid ById { get; set; }
        public string ByName { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; }
    }
}
