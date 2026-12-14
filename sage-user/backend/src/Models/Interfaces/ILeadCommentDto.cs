using System.Collections.Generic;
using System;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.LeadCommentDto"/>.</summary>
    public interface ILeadCommentDto
    {
        long Id { get; set; }
        string Comment { get; set; }
        Guid ById { get; set; }
        string ByName { get; set; }
        DateTime CreatedAtUtc { get; set; }
    }
}
