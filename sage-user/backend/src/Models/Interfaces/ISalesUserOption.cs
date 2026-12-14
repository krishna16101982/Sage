using System.Collections.Generic;
using System;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.SalesUserOption"/>.</summary>
    public interface ISalesUserOption
    {
        Guid Id { get; set; }
        string Name { get; set; }
        string Role { get; set; }
        bool IsActive { get; set; }
    }
}
