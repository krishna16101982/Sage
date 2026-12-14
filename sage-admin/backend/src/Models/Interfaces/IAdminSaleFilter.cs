using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;
using SageCommonLib.Models.Paging;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.Filter.AdminSaleFilter"/>.</summary>
    public interface IAdminSaleFilter
    {
        Guid? SellerId { get; set; }
        Guid? ManagerId { get; set; }
        Guid? CustomerId { get; set; }
        string Search { get; set; }
        string Status { get; set; }
        DateOnly? SoldFrom { get; set; }
        DateOnly? SoldTo { get; set; }
    }
}
