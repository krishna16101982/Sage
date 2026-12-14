using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>A product's or module's logo: PNG as base64, and where the file is kept.</summary>
    public class ProductLogoDto : IProductLogoDto
    {
        public string Data { get; set; } = string.Empty;
        /// <summary>The file, relative to the logo folder (null for a logo uploaded before DDL 044, kept in the database).</summary>
        public string Path { get; set; }
    }
}
