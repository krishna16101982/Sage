using System.Collections.Generic;
using System;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.MasterOption"/>.</summary>
    public interface IMasterOption
    {
        int Id { get; set; }
        string Code { get; set; }
        string Name { get; set; }
        bool IsDefault { get; set; }
    }
}
