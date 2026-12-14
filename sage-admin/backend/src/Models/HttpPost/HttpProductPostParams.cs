using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models.HttpPost
{
    public class HttpProductPostParams : IHttpProductPostParams
    {
        public long CategoryId { get; set; }
        /// <summary>Immutable once created.</summary>
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; }
        /// <summary>What it is counted in on the order form, singular (e.g. Employee); empty = Seat.</summary>
        public string UnitName { get; set; }
        /// <summary>Optional (Cyber Security): a 'SolutionArea' list value id.</summary>
        public int? SolutionAreaId { get; set; }
        /// <summary>Optional: a 'Distributor' list value id (the "Disti").</summary>
        public int? DistributorId { get; set; }
        public int SortOrder { get; set; }
    }
}
