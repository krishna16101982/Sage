using System;
using System.IO;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>
    /// appsettings "OrderFormPdf": where order form PDFs are saved and the fixed header of the PDF.
    /// Relative paths are from the API's content root. The Admin API reads the same StoragePath.
    /// </summary>
    public class OrderFormPdfSettings : IOrderFormPdfSettings
    {
        /// <summary>One folder per order number: {StoragePath}/{SaleNumber}/{SaleNumber}.pdf.</summary>
        public string StoragePath { get; set; } = "../../../storage/order-forms";
        /// <summary>
        /// Product / module logos uploaded in the Admin Panel (the Admin API saves them here; the database keeps each
        /// file's path relative to this folder, DDL 044). Same folder in both APIs.
        /// </summary>
        public string LogoPath { get; set; } = "../../../storage/assets/logos";
        /// <summary>i2k2-logo.png (the company logo in the header). Product logos are in LogoPath.</summary>
        public string AssetsPath { get; set; } = "Assets/OrderForm";
        /// <summary>Optional Roboto-Regular.ttf / Roboto-Bold.ttf; otherwise the system's Segoe UI (Windows) or DejaVu Sans (Linux).</summary>
        public string FontsPath { get; set; } = "Assets/Fonts";
        public string CompanyName { get; set; } = "i2k2 Networks Pvt. Ltd.";
        public string CompanyAddressLine1 { get; set; } = "Spring Meadows Business Park, A-61/B4,";
        public string CompanyAddressLine2 { get; set; } = "Rasoolpur, Sector 63, Noida, UP 201309";
        /// <summary>Label over the seller's manager (or the manager who made the order).</summary>
        public string PocLabel { get; set; } = "Your i2k2 Networks POC";
        /// <summary>"{SignatureName} Signature" box on page 2.</summary>
        public string SignatureName { get; set; } = "i2k2 Networks";

        /// <summary>An absolute path for a configured one (relative = from the content root).</summary>
        public static string Resolve(string _contentRoot, string _path)
            => Path.IsPathRooted(_path) ? _path : Path.GetFullPath(Path.Combine(_contentRoot, _path));

        /// <summary>{root}/{SaleNumber}/{SaleNumber}.pdf (characters not allowed in file names become '_').</summary>
        public static string FileOf(string _root, string _saleNumber)
        {
            string _safe = string.Concat(_saleNumber.Split(Path.GetInvalidFileNameChars()));
            return Path.Combine(_root, _safe, _safe + ".pdf");
        }
    }
}
