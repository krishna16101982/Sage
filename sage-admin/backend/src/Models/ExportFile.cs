using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using SageAdminApi.AppFunctions;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>A file for the controller to send.</summary>
    public class ExportFile : IExportFile
    {
        public string FileName { get; set; } = string.Empty;
        public byte[] Content { get; set; } = Array.Empty<byte>();
        public int RowCount { get; set; }
    }
}
