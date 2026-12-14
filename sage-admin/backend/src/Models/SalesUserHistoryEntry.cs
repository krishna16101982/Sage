using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using SageAdminApi.AppValidations;
using SageCommonLib.AppFunctions;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.Models;
using SageCommonLib.Models.Interfaces;
using SageCommonLib.Models.Paging;
using SP = SageAdminApi.Globals.ApplicationDatabaseConstants.StoredProcedures;
using SageAdminApi.AppFunctions.Interfaces;
using static SageCommonLib.AppFunctions.Sql;
using SageAdminApi.AppFunctions;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>One change to a sales user, from the Admin Panel or from their manager in the User Panel.</summary>
    public class SalesUserHistoryEntry : ISalesUserHistoryEntry
    {
        public DateTime AtUtc { get; set; }
        public Guid? SalesUserId { get; set; }
        public string SalesUserName { get; set; }
        public string Username { get; set; }
        /// <summary>Created, Status, Manager, Role, Details, Cancel requests.</summary>
        public string Change { get; set; } = string.Empty;
        /// <summary>e.g. "Active → Inactive", "Kumar Gaurav → Asha Rao".</summary>
        public string Details { get; set; } = string.Empty;
        public string ByName { get; set; }
        /// <summary>"Admin Panel" or "User Panel".</summary>
        public string ByPanel { get; set; } = string.Empty;
    }
}
