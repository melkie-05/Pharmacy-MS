using System;
using System.Collections.Generic;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class Branch : BaseEntity
    {
        public Guid OrganizationId { get; set; }
        public Organization Organization { get; set; }

        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string ManagerName { get; set; } = string.Empty;
        public bool IsHeadOffice { get; set; }
        public bool IsActive { get; set; } = true;

        public ICollection<Warehouse> Warehouses { get; set; } = new List<Warehouse>();
        public ICollection<CashRegister> CashRegisters { get; set; } = new List<CashRegister>();
        public ICollection<Device> Devices { get; set; } = new List<Device>();
    }
}
