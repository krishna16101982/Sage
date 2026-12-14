using System.Collections.Generic;
using System;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.QuotationUpdateDto"/>.</summary>
    public interface IQuotationUpdateDto
    {
        long Id { get; set; }
        string Kind { get; set; }
        string OldValue { get; set; }
        string NewValue { get; set; }
        string Note { get; set; }
        Guid ById { get; set; }
        string ByName { get; set; }
        DateTime CreatedAtUtc { get; set; }
    }
}
