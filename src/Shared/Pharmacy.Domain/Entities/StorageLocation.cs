using System;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class StorageLocation : BaseEntity
    {
        public Guid WarehouseId { get; set; }
        public Warehouse Warehouse { get; set; }

        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string ZoneType { get; set; } = "Shelf";
        public bool IsActive { get; set; } = true;
    }
}
