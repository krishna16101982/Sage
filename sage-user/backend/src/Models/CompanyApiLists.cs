using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.CompanyApi;
using SageCommonLib.Globals;
using SageCommonLib.Models;
using SageCommonLib.Models.Interfaces;
using SageUserApi.Models;
using Msg = SageUserApi.Globals.ApplicationConstants.Messages;
using SageUserApi.AppFunctions;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>GET api/user/company-api/lists: the i2k2 lists for the Add company page.</summary>
    public class CompanyApiLists : ICompanyApiLists
    {
        public List<CompanyApiListItem> States { get; set; } = new();
        public List<CompanyApiListItem> Industries { get; set; } = new();
        /// <summary>Empty when i2k2's business type API is not set up or did not answer (then it is not required).</summary>
        public List<CompanyApiListItem> BusinessTypes { get; set; } = new();
        /// <summary>Empty when i2k2's type of customer API is not set up or did not answer (then it is not required).</summary>
        public List<CompanyApiListItem> CustomerTypes { get; set; } = new();
        /// <summary>Why a list is empty, for the page to show.</summary>
        public List<string> Warnings { get; set; } = new();
    }
}
