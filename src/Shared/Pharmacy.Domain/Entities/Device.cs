using System;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class Device : BaseEntity
    {
        public Guid BranchId { get; set; }
        public Branch Branch { get; set; }

        public string DeviceCode { get; set; } = string.Empty;
        public string MachineName { get; set; } = string.Empty;
        public string DeviceType { get; set; } = "Workstation";
        public bool IsActive { get; set; } = true;
        public DateTime LastSeenAtUtc { get; set; } = DateTime.UtcNow;
    }
}
