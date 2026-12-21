using System;
using System.Collections.Concurrent;
using System.Linq;
using IranJob.SharedKernel.Logs;

namespace IranJob.SharedKernel.Logs;

/// <summary>
/// In-memory audit log service.
/// </summary>
/// <remarks>
/// This service maintains an in-memory cache of audit events with a time-based retention policy.
/// In production, a proper persistent sink (Seq, SQL Server, Elasticsearch) should be configured
/// via the Serilog configuration to guarantee durable audit history.
/// </remarks>
public sealed class AuditLogService : IAuditLogService
{
    private static readonly ConcurrentBag<AuditLog> _recentLogs = new();
    private static readonly TimeSpan _retention = TimeSpan.FromDays(30);

    /// <summary>
    /// Records an audit event.
    /// </summary>
    /// <param name="actorUserId">The user who performed the action.</param>
    /// <param name="action">The type of action (e.g., "Create", "Update", "Delete", "Login").</param>
    /// <param name="targetEntityType">The type of entity affected (e.g., "CandidateProfile", "JobPosting").</param>
    /// <param name="targetEntityId">The ID of the entity affected.</param>
    /// <param name="properties">Additional key-value properties for the audit event.</param>
    public void RecordAsync(
        Guid actorUserId,
        string action,
        string targetEntityType,
        Guid targetEntityId,
        params (string key, object? value)[] properties)
    {
        var log = new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = actorUserId,
            Action = action,
            TargetEntityType = targetEntityType,
            TargetEntityId = targetEntityId,
            Timestamp = DateTimeOffset.UtcNow,
            Properties = properties.ToDictionary(kvp => kvp.key, kvp => kvp.value ).ToArray().ToDictionary(kvp => kvp.Key, kvp => kvp.Value)
        };

        _recentLogs.Add(log);

        // Remove old logs outside retention period
        var cutoff = DateTimeOffset.UtcNow - _retention;
        while (_recentLogs.Count > 0 && _recentLogs.First().Timestamp < cutoff)
        {
            _recentLogs.TryTake(out _);
        }
    }

    /// <summary>
    /// Retrieves the last N audit events.
    /// </summary>
    /// <param name="count">The number of events to retrieve.</param>
    /// <returns>A list of audit log records.</returns>
    public IReadOnlyList<AuditLog> GetRecentAsync(int count = 50)
    {
        return _recentLogs
            .OrderByDescending(l => l.Timestamp)
            .Take(count)
            .ToList()
            .AsReadOnly();
    }
}