using System.Threading.Tasks;
using System.Threading;
using System;
using Microsoft.AspNetCore.Mvc;
using SageAdminApi.AppFunctions;
using SageAdminApi.Controllers;
using SageAdminApi.Globals;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.CompanyApi;
using SageCommonLib.Models.Interfaces;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.CompanyApiCheckDto"/>.</summary>
    public interface ICompanyApiCheckDto
    {
        bool Configured { get; set; }
        bool Connected { get; set; }
        string Message { get; set; }
        string UserId { get; set; }
        string Name { get; set; }
        string Email { get; set; }
        bool IsManager { get; set; }
        DateTime? LoggedInAtUtc { get; set; }
        int? ResponseCode { get; set; }
        int? HttpStatus { get; set; }
    }
}
