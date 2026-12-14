using System;
using SageCommonLib.Globals;
using SageUserApi.Globals;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>The signed-in sales user as the User Panel sees it.</summary>
    public class CurrentSalesUserResponse : ICurrentSalesUserResponse
    {
        public Guid Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        /// <summary>SalesPerson or SalesManager.</summary>
        public string Role { get; set; } = string.Empty;
        /// <summary>True for a sales manager (they can also see their team's sales).</summary>
        public bool IsManager { get; set; }
        /// <summary>The sales person's manager (null for a manager).</summary>
        public string ManagerName { get; set; }
        public bool MustChangePassword { get; set; }
        /// <summary>A sales person whose manager allows them to ask for sales to be cancelled (managers cancel directly).</summary>
        public bool CanRequestCancellation { get; set; }
    }
}
