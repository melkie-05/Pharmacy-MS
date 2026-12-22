using System;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class CashRegister : BaseEntity
    {
        public Guid BranchId { get; set; }
        public Branch Branch { get; set; }

        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }
}
