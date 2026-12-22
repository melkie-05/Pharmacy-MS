using System;
using System.Collections.Generic;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class Warehouse : BaseEntity
    {
        public Guid BranchId { get; set; }
        public Branch Branch { get; set; }

        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool IsDefault { get; set; }
        public bool IsColdChainCapable { get; set; }
        public bool IsActive { get; set; } = true;

        public ICollection<StorageLocation> Locations { get; set; } = new List<StorageLocation>();
    }
}
