using System;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class ProductAttachment : BaseEntity
    {
        public Guid ProductId { get; set; }
        public Product Product { get; set; }

        public string FileName { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public string DocumentType { get; set; } = "General";
        public string Notes { get; set; } = string.Empty;
    }
}
