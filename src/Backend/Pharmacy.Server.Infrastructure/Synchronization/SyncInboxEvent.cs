namespace Pharmacy.Server.Infrastructure.Synchronization;

/// <summary>
/// Server-side idempotent inbox record for incoming branch/workstation outbox events.
/// Prevents duplicate processing and tracks conflict/reconciliation state.
/// </summary>
public sealed class SyncInboxEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid IdempotencyKey { get; set; }
    public Guid DeviceId { get; set; }
    public Guid BranchId { get; set; }
    public string EntityName { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public string OperationType { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = string.Empty;
    public string Status { get; set; } = "Accepted";
    public string? ConflictReason { get; set; }
    public DateTime ReceivedAtUtc { get; set; }
    public DateTime? ProcessedAtUtc { get; set; }
}
