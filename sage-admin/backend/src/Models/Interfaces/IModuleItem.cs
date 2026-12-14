using System.Collections.Generic;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.ModuleItem"/>.</summary>
    public interface IModuleItem
    {
        string Code { get; set; }
        string Name { get; set; }
    }
}
