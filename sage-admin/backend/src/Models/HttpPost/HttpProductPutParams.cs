using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models.HttpPost
{
    public class HttpProductPutParams : IHttpProductPutParams
    {
        /// <summary>The product may move to another active category.</summary>
        public long CategoryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; }
        /// <summary>What it is counted in on the order form, singular (e.g. Employee); empty = Seat.</summary>
        public string UnitName { get; set; }
        /// <summary>Optional (Cyber Security): a 'SolutionArea' list value id.</summary>
        public int? SolutionAreaId { get; set; }
        /// <summary>Optional: a 'Distributor' list value id (the "Disti").</summary>
        public int? DistributorId { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
