using System.Collections.Generic;
using System;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.LeadCategoryOption"/>.</summary>
    public interface ILeadCategoryOption
    {
        long Id { get; set; }
        string Name { get; set; }
    }
}
