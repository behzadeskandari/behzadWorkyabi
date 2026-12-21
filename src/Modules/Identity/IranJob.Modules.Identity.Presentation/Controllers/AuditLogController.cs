using Asp.Versioning;
using IranJob.SharedKernel.Logs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace IranJob.Modules.Identity.Presentation.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/audit")]
[ApiVersion("1.0")]
[Authorize(Roles = "Admin,SuperAdmin")]
public sealed class AuditLogController(IAuditLogService auditLogService) : ControllerBase
{
    /// <summary>
    /// Records an audit event.
    /// </summary>
    /// <param name="action">The type of action.</param>
    /// <param name="targetEntityType">The type of entity affected.</param>
    /// <param name="targetEntityId">The ID of the entity affected.</param>
    /// <param name="properties">Additional key-value properties.</param>
    [HttpPost("record")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public IActionResult Record([FromBody] AuditRecordRequestWithoutActor request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        // Derive actor user ID from authenticated user claims - never trust client-supplied identity
        var actorUserIdGuid = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (actorUserIdGuid == null || !Guid.TryParse(actorUserIdGuid, out var actorUserId))
        {
            throw new UnauthorizedAccessException("Actor user ID could not be determined from authentication context.");
        }

        auditLogService.RecordAsync(
            actorUserId,
            request.Action,
            request.TargetEntityType,
            request.TargetEntityId,
            request.Properties.AsEnumerable().Select(kvp => (kvp.Key, kvp.Value)).ToArray());

        return Accepted();
    }

    /// <summary>
    /// Retrieves the last N audit events.
    /// </summary>
    [HttpGet("recent/{count}")]
    [ProducesResponseType(typeof(AuditLog[]), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public IActionResult Recent(int count = 50)
    {
        var logs = auditLogService.GetRecentAsync(count);
        return Ok(logs.ToArray());
    }

    /// <summary>
    /// Request DTO for recording an audit event (actor user ID is derived from authentication context).
    /// </summary>
    public sealed class AuditRecordRequestWithoutActor
    {
        /// <summary>
        /// The type of action (e.g., "Create", "Update", "Delete", "Login").
        /// </summary>
        public required string Action { get; set; }

        /// <summary>
        /// The type of entity affected (e.g., "CandidateProfile", "JobPosting").
        /// </summary>
        public required string TargetEntityType { get; set; }

        /// <summary>
        /// The ID of the entity affected.
        /// </summary>
        public required Guid TargetEntityId { get; set; }

        /// <summary>
        /// Additional key-value properties for the audit event.
        /// </summary>
        public required IReadOnlyDictionary<string, object?> Properties { get; set; }
    }
}