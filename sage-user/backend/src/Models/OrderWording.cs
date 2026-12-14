using System;
using System.Collections.Generic;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>
    /// The order form's wording, section by section ("Edit wording by section"). The standard text comes from Settings >
    /// Order form wording; the seller may change any section for one order. Lines are separated by new lines.
    /// </summary>
    public class OrderWording : IOrderWording
    {
        public string SignReturnLine { get; set; }
        public string SignReturnInstruction { get; set; }
        public string OrderNotes { get; set; }
        /// <summary>Only used when the order has free months.</summary>
        public string FreeMonthNote { get; set; }
        /// <summary>An extra line item printed with the product (e.g. bundled seats); optional.</summary>
        public string ExtraItemTitle { get; set; }
        public string ExtraItemDescription { get; set; }
        public string ProductTitle { get; set; }
        public string ProductDescription { get; set; }
        public string PeriodLine { get; set; }
        public string TaxInformation { get; set; }
        /// <summary>One clause per line.</summary>
        public string SignatureClauses { get; set; }
        /// <summary>One line per row.</summary>
        public string Footer { get; set; }
    }
}
