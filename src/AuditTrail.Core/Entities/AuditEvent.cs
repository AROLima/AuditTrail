namespace AuditTrail.Core.Entities;

public sealed class AuditEvent
{
    public Guid Id { get; }
    public string ActorId { get; }
    public string Action { get; }
    public string EntityType { get; }
    public string EntityId { get; }
    public string? OldValues { get; }
    public string? NewValues { get; }
    public DateTimeOffset OccurredAt { get; }

    public AuditEvent(
        string actorId,
        string action,
        string entityType,
        string entityId,
        string? oldValues = null,
        string? newValues = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actorId);
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        ArgumentException.ThrowIfNullOrWhiteSpace(entityType);
        ArgumentException.ThrowIfNullOrWhiteSpace(entityId);

        Id = Guid.NewGuid();
        ActorId = actorId;
        Action = action;
        EntityType = entityType;
        EntityId = entityId;
        OldValues = oldValues;
        NewValues = newValues;
        OccurredAt = DateTimeOffset.UtcNow;
    }
}