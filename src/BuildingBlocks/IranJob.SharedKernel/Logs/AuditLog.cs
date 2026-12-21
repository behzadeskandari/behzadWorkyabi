/// <summary>
/// Record of a business audit event.
/// </summary>
public sealed record AuditLog
{
    /// <summary>
    /// Unique identifier for the audit record.
    /// </summary>
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>
    /// The timestamp when the action occurred.
    /// </summary>
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// The identifier of the user/actor who performed the action.
    /// </summary>
    public Guid ActorUserId { get; init; }

    /// <summary>
    /// The type of action that was performed (e.g., "Create", "Update", "Delete", "Login", "Logout").
    /// </summary>
    public string Action { get; init; } = string.Empty;

    /// <summary>
    /// The name of the target entity type (e.g., "CandidateProfile", "JobPosting", "EmployerProfile").
    /// </summary>
    public string TargetEntityType { get; init; } = string.Empty;

    /// <summary>
    /// The unique identifier of the target entity affected by the action.
    /// </summary>
    public Guid TargetEntityId { get; init; }

    /// <summary>
    /// Additional properties/context for the audit event (e.g., IP address, request ID, outcome).
    /// </summary>
    public IReadOnlyDictionary<string, object?> Properties { get; init; } = new Dictionary<string, object?>();

    /// <summary>
    /// Creates a new audit log record.
    /// </summary>
    /// <param name="actorUserId">The user who performed the action.</param>
    /// <param name="action">The type of action.</param>
    /// <param name="targetEntityType">The type of entity affected.</param>
    /// <param name="targetEntityId">The ID of the entity affected.</param>
    /// <param name="properties">Additional key-value properties.</param>
    public static AuditLog Create(
        Guid actorUserId,
        string action,
        string targetEntityType,
        Guid targetEntityId,
        params (string key, object? value)[] properties)
    {
        var dict = new Dictionary<string, object?>();
        foreach (var (key, value) in properties)
        {
            dict[key] = value;
        }

        return new AuditLog
        {
            ActorUserId = actorUserId,
            Action = action,
            TargetEntityType = targetEntityType,
            TargetEntityId = targetEntityId,
            Properties = dict
        };
    }
}