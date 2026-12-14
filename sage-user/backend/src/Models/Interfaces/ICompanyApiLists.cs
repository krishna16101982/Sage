using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Threading;
using System;
using Msg = SageUserApi.Globals.ApplicationConstants.Messages;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.CompanyApi;
using SageCommonLib.Globals;
using SageCommonLib.Models.Interfaces;
using SageCommonLib.Models;
using SageUserApi.AppFunctions;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.CompanyApiLists"/>.</summary>
    public interface ICompanyApiLists
    {
        List<CompanyApiListItem> States { get; set; }
        List<CompanyApiListItem> Industries { get; set; }
        List<CompanyApiListItem> BusinessTypes { get; set; }
        List<CompanyApiListItem> CustomerTypes { get; set; }
        List<string> Warnings { get; set; }
    }
}
