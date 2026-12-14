using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>A Module / Solution of a product, e.g. Freshworks "IT Service". Only chosen and shown on orders.</summary>
    public class ProductModuleDto : IProductModuleDto
    {
        public long Id { get; set; }
        public long ProductId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int SortOrder { get; set; }
        public bool IsActive { get; set; }
        /// <summary>Its own logo (else the product's is printed).</summary>
        public bool HasLogo { get; set; }
        /// <summary>The logo file, relative to the logo folder, e.g. module-5.png.</summary>
        public string LogoPath { get; set; }
        public string LogoVersion { get; set; }
    }
}
