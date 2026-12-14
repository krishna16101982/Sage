using System;
using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models.Filter
{
    /// <summary>Query string of GET api/admin/leads.</summary>
    public class AdminLeadFilter : SageCommonLib.Models.Paging.HttpPaging, IAdminLeadFilter
    {
        /// <summary>Lead number, company, client or person name.</summary>
        public string Search { get; set; }
        public int? StatusId { get; set; }
        public int? ProductId { get; set; }
        public Guid? AssignedId { get; set; }
        public Guid? GeneratedById { get; set; }
        /// <summary>The lead's created date.</summary>
        public DateOnly? From { get; set; }
        public DateOnly? To { get; set; }
    }
}
