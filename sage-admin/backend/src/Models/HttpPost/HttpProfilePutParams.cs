using System;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models.HttpPost
{
    /// <summary>PUT api/admin/profile: the signed-in admin's own name and mobile number (email, group and status are changed by an administrator).</summary>
    public class HttpProfilePutParams : IHttpProfilePutParams
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string MobileNumber { get; set; }
    }
}
