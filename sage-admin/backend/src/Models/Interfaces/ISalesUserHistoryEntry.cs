using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;
using System.Text;
using System.Threading.Tasks;
using System.Threading;
using System;
using Microsoft.Data.SqlClient;
using SP = SageAdminApi.Globals.ApplicationDatabaseConstants.StoredProcedures;
using SageAdminApi.AppFunctions.Interfaces;
using SageAdminApi.AppFunctions;
using SageAdminApi.AppValidations;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.AppFunctions;
using SageCommonLib.Models.Interfaces;
using SageCommonLib.Models.Paging;
using SageCommonLib.Models;
using static SageCommonLib.AppFunctions.Sql;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.SalesUserHistoryEntry"/>.</summary>
    public interface ISalesUserHistoryEntry
    {
        DateTime AtUtc { get; set; }
        Guid? SalesUserId { get; set; }
        string SalesUserName { get; set; }
        string Username { get; set; }
        string Change { get; set; }
        string Details { get; set; }
        string ByName { get; set; }
        string ByPanel { get; set; }
    }
}
