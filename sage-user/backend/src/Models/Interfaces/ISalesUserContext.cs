using System.Collections.Generic;
using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.SalesUserContext"/>.</summary>
    public interface ISalesUserContext
    {
        long Id { get; set; }
        Guid PublicId { get; set; }
        string Role { get; set; }
        string Name { get; set; }
        bool CanRequestCancellation { get; set; }
        bool IsManager { get; }
    }
}
