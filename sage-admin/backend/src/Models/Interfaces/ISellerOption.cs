using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;
using SageCommonLib.Models.Paging;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.SellerOption"/>.</summary>
    public interface ISellerOption
    {
        Guid Id { get; set; }
        string Name { get; set; }
        string Role { get; set; }
        string Status { get; set; }
        string ManagerName { get; set; }
    }
}
