using System;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class ProductBatch : BaseEntity
    {
        public Guid ProductId { get; set; }
        public Product Product { get; set; }

        public string BatchNumber { get; set; } = string.Empty;
        public DateTime? ManufactureDateUtc { get; set; }
        public DateTime? ExpiryDateUtc { get; set; }
        public Guid? SupplierId { get; set; }
        public decimal UnitCost { get; set; }
        public string Status { get; set; } = "Active";
        public DateTime ReceivedAtUtc { get; set; } = DateTime.UtcNow;
    }
}
