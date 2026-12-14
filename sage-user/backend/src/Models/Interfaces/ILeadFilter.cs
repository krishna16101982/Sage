using System.Collections.Generic;
using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.Filter.LeadFilter"/>.</summary>
    public interface ILeadFilter
    {
        string Search { get; set; }
        int? StatusId { get; set; }
        int? ProductId { get; set; }
        Guid? AssignedId { get; set; }
        Guid? GeneratedById { get; set; }
        string Aging { get; set; }
        DateOnly? From { get; set; }
        DateOnly? To { get; set; }
        bool WithoutOrder { get; set; }
    }
}
