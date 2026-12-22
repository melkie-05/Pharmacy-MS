using System;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    /// <summary>
    /// Immutable audit log entry for sensitive security, inventory, financial, and configuration events.
    /// </summary>
    public class AuditLog : BaseEntity
    {
        public Guid? UserId { get; set; }
        public string Username { get; set; } = "System";
        public string Action { get; set; } = string.Empty;
        public string EntityName { get; set; } = string.Empty;
        public string EntityId { get; set; } = string.Empty;
        public string BeforeValuesJson { get; set; }
        public string AfterValuesJson { get; set; }
        public string Reason { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public Guid? BranchId { get; set; }
        public string ReferenceTransaction { get; set; }
        public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    }
}
