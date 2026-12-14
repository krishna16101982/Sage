using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Threading.Tasks;
using System.Threading;
using System;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using SageAdminApi.AppFunctions.Interfaces;
using SageAdminApi.AppFunctions;
using SageAdminApi.AppValidations;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.AppFunctions;
using SageCommonLib.Globals;
using SageCommonLib.Models.Interfaces;
using SageCommonLib.Models;
using static SageCommonLib.AppFunctions.Sql;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.OrderFormPdfFile"/>.</summary>
    public interface IOrderFormPdfFile
    {
        byte[] Content { get; set; }
        string FileName { get; set; }
    }
}
