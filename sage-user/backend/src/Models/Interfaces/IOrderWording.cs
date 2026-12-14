using System.Collections.Generic;
using System;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.OrderWording"/>.</summary>
    public interface IOrderWording
    {
        string SignReturnLine { get; set; }
        string SignReturnInstruction { get; set; }
        string OrderNotes { get; set; }
        string FreeMonthNote { get; set; }
        string ExtraItemTitle { get; set; }
        string ExtraItemDescription { get; set; }
        string ProductTitle { get; set; }
        string ProductDescription { get; set; }
        string PeriodLine { get; set; }
        string TaxInformation { get; set; }
        string SignatureClauses { get; set; }
        string Footer { get; set; }
    }
}
