using System;
using System.Collections.Generic;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>The signed-in sales user as the business functions need it (internal id and role).</summary>
    public class SalesUserContext : ISalesUserContext
    {
        public long Id { get; set; }
        public Guid PublicId { get; set; }
        public string Role { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool CanRequestCancellation { get; set; }
        public bool IsManager => Role == Globals.ApplicationDatabaseConstants.SalesRoles.SalesManager;
    }
}
