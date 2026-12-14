using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;
using SageCommonLib.Models.Paging;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.AdminSaleUpdateDto"/>.</summary>
    public interface IAdminSaleUpdateDto
    {
        long Id { get; set; }
        string Kind { get; set; }
        string OldValue { get; set; }
        string NewValue { get; set; }
        string Note { get; set; }
        string ByName { get; set; }
        DateTime CreatedAtUtc { get; set; }
    }
}
