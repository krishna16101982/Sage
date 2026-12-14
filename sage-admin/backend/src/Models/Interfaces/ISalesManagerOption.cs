using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.SalesManagerOption"/>.</summary>
    public interface ISalesManagerOption
    {
        Guid Id { get; set; }
        string Name { get; set; }
        string Username { get; set; }
        int TeamSize { get; set; }
    }
}
