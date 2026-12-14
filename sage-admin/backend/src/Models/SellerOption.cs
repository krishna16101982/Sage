using System;
using SageCommonLib.Models.Paging;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>A sales user for the sales filters (everyone who can sell, including inactive ones).</summary>
    public class SellerOption : ISellerOption
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string ManagerName { get; set; }
    }
}
