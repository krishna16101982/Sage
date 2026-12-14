using System.Collections.Generic;
using System;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.LeadListOption"/>.</summary>
    public interface ILeadListOption
    {
        int Id { get; set; }
        string Name { get; set; }
        long? CategoryId { get; set; }
    }
}
