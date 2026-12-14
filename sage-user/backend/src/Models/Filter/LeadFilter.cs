using System;
using System.Collections.Generic;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models.Filter
{
    /// <summary>Query string of GET api/user/leads (paged in dbo.usp_Lead_GetPaged).</summary>
    public class LeadFilter : HttpPaging, ILeadFilter
    {
        /// <summary>Lead number, company, client or person name.</summary>
        public string Search { get; set; }
        public int? StatusId { get; set; }
        public int? ProductId { get; set; }
        public Guid? AssignedId { get; set; }
        public Guid? GeneratedById { get; set; }
        /// <summary>lt7, 7to30, 31to60 or gt60 (days since the created date).</summary>
        public string Aging { get; set; }
        public DateOnly? From { get; set; }
        public DateOnly? To { get; set; }
        /// <summary>Only leads no order was made from yet (the order form's lead picker).</summary>
        public bool WithoutOrder { get; set; }
    }
}
