using System;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class ProductBarcode : BaseEntity
    {
        public Guid ProductId { get; set; }
        public Product Product { get; set; }

        public string Barcode { get; set; } = string.Empty;
        public Guid? UnitId { get; set; }
        public Unit Unit { get; set; }
        public bool IsPrimary { get; set; }
    }
}
