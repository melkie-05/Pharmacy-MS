using System;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class UnitConversion : BaseEntity
    {
        public Guid ProductId { get; set; }
        public Product Product { get; set; }

        public Guid FromUnitId { get; set; }
        public Unit FromUnit { get; set; }

        public Guid ToUnitId { get; set; }
        public Unit ToUnit { get; set; }

        public decimal ConversionFactor { get; set; } = 1m;
        public bool IsActive { get; set; } = true;
    }
}
