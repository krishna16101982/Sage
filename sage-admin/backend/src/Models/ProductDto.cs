using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    public class ProductDto : IProductDto
    {
        public long Id { get; set; }
        public long CategoryId { get; set; }
        /// <summary>Immutable once created.</summary>
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; }
        /// <summary>What it is counted in on the order form, singular (e.g. Employee); null = Seat (DDL 042).</summary>
        public string UnitName { get; set; }
        /// <summary>Cyber Security: the solution area (MasterValues 'SolutionArea', DDL 054); null = none.</summary>
        public int? SolutionAreaId { get; set; }
        public string SolutionAreaName { get; set; }
        /// <summary>The distributor ("Disti", MasterValues 'Distributor', DDL 054); null = none.</summary>
        public int? DistributorId { get; set; }
        public string DistributorName { get; set; }
        /// <summary>A logo is uploaded (printed on the order form PDF / Word).</summary>
        public bool HasLogo { get; set; }
        /// <summary>The logo file, relative to the logo folder (OrderFormPdf:LogoPath), e.g. product-12.png (DDL 044).</summary>
        public string LogoPath { get; set; }
        /// <summary>Changes when the logo changes (for the screen to load the new one).</summary>
        public string LogoVersion { get; set; }
        public List<ProductPlanDto> Plans { get; set; } = new List<ProductPlanDto>();
        /// <summary>Module / Solutions (DDL 037): chosen and shown on orders; the plans are the product's.</summary>
        public List<ProductModuleDto> Modules { get; set; } = new List<ProductModuleDto>();
    }
}
