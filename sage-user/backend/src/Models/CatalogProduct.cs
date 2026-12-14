using System;
using System.Collections.Generic;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    public class CatalogProduct : ICatalogProduct
    {
        public long Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; }
        public List<CatalogPlan> Plans { get; set; } = new List<CatalogPlan>();
        /// <summary>Module / Solutions (DDL 037), active ones: when there are any, the order form asks for one. The plans
        /// are the product's, the same for every module.</summary>
        public List<CatalogModule> Modules { get; set; } = new List<CatalogModule>();
        /// <summary>What it is counted in, singular (e.g. Employee); null = Seat (DDL 042).</summary>
        public string UnitName { get; set; }
        /// <summary>Cyber Security products: the solution area (e.g. Endpoint Security); null = none (DDL 054).</summary>
        public string SolutionArea { get; set; }
        /// <summary>The distributor ("Disti", e.g. iValue); null = none (DDL 054).</summary>
        public string Distributor { get; set; }
        /// <summary>The product's own standard order form wording (DDL 041); null sections use the general text.</summary>
        public OrderWording Wording { get; set; }
    }
}
