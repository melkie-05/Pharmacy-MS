using System;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class TaxCode : BaseEntity
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string TaxType { get; set; } = "StandardVat";
        public decimal Rate { get; set; }
        public bool IsInclusive { get; set; }
        public DateTime EffectiveFromUtc { get; set; } = DateTime.UtcNow;
        public DateTime? EffectiveToUtc { get; set; }
        public bool IsDefault { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
