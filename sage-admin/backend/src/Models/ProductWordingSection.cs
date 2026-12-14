using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>One section of a product's standard order form wording (DDL 041).</summary>
    public class ProductWordingSection : IProductWordingSection
    {
        /// <summary>signReturnLine, signReturnInstruction, orderNotes, freeMonthNote, taxInformation, signatureClauses or footer.</summary>
        public string Key { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        /// <summary>The product's own text; null = the general text is used.</summary>
        public string Value { get; set; }
        /// <summary>The general text (Settings > OrderForm.*), shown for comparison.</summary>
        public string Standard { get; set; }
    }
}
