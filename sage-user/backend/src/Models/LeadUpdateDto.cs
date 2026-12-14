using System;
using System.Collections.Generic;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>One row of a lead's history ("View All Updates").</summary>
    public class LeadUpdateDto : ILeadUpdateDto
    {
        public long Id { get; set; }
        /// <summary>Created (NewValue = the lead number), Changed (Field went from OldValue to NewValue), Comment (NewValue = the
        /// comment) or Order (NewValue = the order number).</summary>
        public string Kind { get; set; } = string.Empty;
        public string Field { get; set; }
        public string OldValue { get; set; }
        public string NewValue { get; set; }
        public Guid ById { get; set; }
        public string ByName { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; }
    }
}
