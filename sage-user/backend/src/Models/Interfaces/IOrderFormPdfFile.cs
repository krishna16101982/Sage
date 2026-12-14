using System.IO;
using System;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.OrderFormPdfFile"/>.</summary>
    public interface IOrderFormPdfFile
    {
        byte[] Content { get; set; }
        string FileName { get; set; }
    }
}
