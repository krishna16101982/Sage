using System;
using System.Collections.Generic;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>One row of a quotation's log: Created (NewValue = QT number), Status (OldValue -> NewValue, Note = the order
    /// number when approved) or Comment (NewValue = the comment).</summary>
    public class QuotationUpdateDto : IQuotationUpdateDto
    {
        public long Id { get; set; }
        public string Kind { get; set; } = string.Empty;
        public string OldValue { get; set; }
        public string NewValue { get; set; }
        public string Note { get; set; }
        public Guid ById { get; set; }
        public string ByName { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; }
    }
}
