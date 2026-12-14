using System.Collections.Generic;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.MenuItem"/>.</summary>
    public interface IMenuItem
    {
        string Code { get; set; }
        string Name { get; set; }
        string Category { get; set; }
        string Path { get; set; }
    }
}
