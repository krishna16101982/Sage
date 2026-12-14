using System;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models.HttpPost
{
    public class HttpSalesUserPutParams : IHttpSalesUserPutParams
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string MobileNumber { get; set; }
        public string Role { get; set; } = "SalesPerson";
        public Guid? ManagerId { get; set; }
    }
}
