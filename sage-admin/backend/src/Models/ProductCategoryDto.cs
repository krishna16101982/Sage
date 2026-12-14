using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    public class ProductCategoryDto : IProductCategoryDto
    {
        public long Id { get; set; }
        /// <summary>Immutable once created.</summary>
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; }
        public List<ProductDto> Products { get; set; } = new List<ProductDto>();
    }
}
