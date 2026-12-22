using System;

namespace Pharmacy.Domain.Common
{
    /// <summary>
    /// Base entity for all persistent domain objects with UUID identity, UTC audit timestamps, and optimistic concurrency.
    /// </summary>
    public abstract class BaseEntity
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAtUtc { get; set; }
        public Guid? CreatedBy { get; set; }
        public Guid? UpdatedBy { get; set; }
        public int Version { get; set; } = 1;
    }
}
