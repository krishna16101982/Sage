using System.IO;
using System;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.OrderFormPdfSettings"/>.</summary>
    public interface IOrderFormPdfSettings
    {
        string StoragePath { get; set; }
        string LogoPath { get; set; }
        string AssetsPath { get; set; }
        string FontsPath { get; set; }
        string CompanyName { get; set; }
        string CompanyAddressLine1 { get; set; }
        string CompanyAddressLine2 { get; set; }
        string PocLabel { get; set; }
        string SignatureName { get; set; }
    }
}
