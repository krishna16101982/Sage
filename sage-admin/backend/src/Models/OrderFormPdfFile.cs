using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using SageAdminApi.AppValidations;
using SageCommonLib.AppFunctions;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.Globals;
using SageCommonLib.Models;
using SageCommonLib.Models.Interfaces;
using SageAdminApi.AppFunctions.Interfaces;
using static SageCommonLib.AppFunctions.Sql;
using SageAdminApi.AppFunctions;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>A saved order form PDF to send.</summary>
    public class OrderFormPdfFile : IOrderFormPdfFile
    {
        public byte[] Content { get; set; } = Array.Empty<byte>();
        public string FileName { get; set; } = string.Empty;
    }
}
