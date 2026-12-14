using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System;
using SageAdminApi.AppFunctions;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.ExportFile"/>.</summary>
    public interface IExportFile
    {
        string FileName { get; set; }
        byte[] Content { get; set; }
        int RowCount { get; set; }
    }
}
