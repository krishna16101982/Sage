using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using SageAdminApi.AppFunctions;
using SageAdminApi.Globals;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.CompanyApi;
using SageCommonLib.Models.Interfaces;
using SageAdminApi.Controllers;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>GET api/admin/company-api/check.</summary>
    public class CompanyApiCheckDto : ICompanyApiCheckDto
    {
        public bool Configured { get; set; }
        public bool Connected { get; set; }
        public string Message { get; set; } = string.Empty;
        public string UserId { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public bool IsManager { get; set; }
        public DateTime? LoggedInAtUtc { get; set; }
        /// <summary>The API's response_code when it refused.</summary>
        public int? ResponseCode { get; set; }
        /// <summary>The HTTP status when the server answered with an error page (404 = wrong address).</summary>
        public int? HttpStatus { get; set; }
    }
}
