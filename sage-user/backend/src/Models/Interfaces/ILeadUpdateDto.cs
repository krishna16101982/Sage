using System.Collections.Generic;
using System;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.LeadUpdateDto"/>.</summary>
    public interface ILeadUpdateDto
    {
        long Id { get; set; }
        string Kind { get; set; }
        string Field { get; set; }
        string OldValue { get; set; }
        string NewValue { get; set; }
        Guid ById { get; set; }
        string ByName { get; set; }
        DateTime CreatedAtUtc { get; set; }
    }
}
