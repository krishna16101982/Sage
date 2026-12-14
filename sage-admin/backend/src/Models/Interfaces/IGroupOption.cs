using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.GroupOption"/>.</summary>
    public interface IGroupOption
    {
        Guid Id { get; set; }
        string Name { get; set; }
        string Code { get; set; }
    }
}
