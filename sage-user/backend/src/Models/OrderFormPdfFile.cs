using System;
using System.IO;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>A PDF ready to send.</summary>
    public class OrderFormPdfFile : IOrderFormPdfFile
    {
        public byte[] Content { get; set; } = Array.Empty<byte>();
        public string FileName { get; set; } = string.Empty;
    }
}
