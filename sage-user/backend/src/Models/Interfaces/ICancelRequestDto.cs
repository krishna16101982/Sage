using System.Collections.Generic;
using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.CancelRequestDto"/>.</summary>
    public interface ICancelRequestDto
    {
        Guid Id { get; set; }
        Guid SaleId { get; set; }
        string SaleNumber { get; set; }
        string CustomerName { get; set; }
        string ProductName { get; set; }
        decimal SaleAmount { get; set; }
        Guid RequestedById { get; set; }
        string RequestedByName { get; set; }
        string Reason { get; set; }
        string Status { get; set; }
        DateTime RequestedAtUtc { get; set; }
        string DecidedByName { get; set; }
        DateTime? DecidedAtUtc { get; set; }
        string DecisionNote { get; set; }
    }
}
