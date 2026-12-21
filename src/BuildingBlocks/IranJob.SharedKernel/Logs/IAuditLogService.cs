/// <summary>
/// Service for recording and retrieving audit log events.
/// </summary>
public interface IAuditLogService
{
    /// <summary>
    /// Records an audit event.
    /// </summary>
    /// <param name="actorUserId">The user who performed the action.</param>
    /// <param name="action">The type of action (e.g., "Create", "Update", "Delete", "Login").</param>
    /// <param name="targetEntityType">The type of entity affected (e.g., "CandidateProfile", "JobPosting").</param>
    /// <param name="targetEntityId">The ID of the entity affected.</param>
    /// <param name="properties">Additional key-value properties for the audit event.</param>
    void RecordAsync(
        Guid actorUserId,
        string action,
        string targetEntityType,
        Guid targetEntityId,
        params (string key, object? value)[] properties);

    /// <summary>
    /// Retrieves the last N audit events.
    /// </summary>
    /// <param name="count">The number of events to retrieve.</param>
    /// <returns>A list of audit log records.</returns>
    IReadOnlyList<AuditLog> GetRecentAsync(int count = 50);
}