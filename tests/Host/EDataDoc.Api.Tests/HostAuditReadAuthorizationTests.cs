using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Api.Adapters;
using EDataDoc.Modules.Audit.Application.Ports;
using Xunit;

namespace EDataDoc.Api.Tests;

/// <summary>
/// US-053 (R-AUDIT-02) — La garde de LECTURE du journal d'audit journalise désormais ses REFUS via le flux
/// security-access (DEC-0036) : un rôle non habilité (403) laisse une trace « Denied » ; un rôle habilité
/// passe sans trace parasite. La réponse HTTP reste un 403 neutre (mappée par l'endpoint).
/// </summary>
public sealed class HostAuditReadAuthorizationTests
{
    [Fact]
    public async Task Denied_audit_read_is_journaled_as_security_event()
    {
        var audit = new RecordingAccessAuditSink();
        var sut = new HostAuditReadAuthorization(audit, new FixedClock());

        var allowed = await sut.CanReadAuditTrailAsync(
            new AuditReadContext("prof-003", nameof(Role.P03_DSG), MissionScope: null), CancellationToken.None);

        Assert.False(allowed);
        Assert.Contains(audit.Entries, e =>
            e.Outcome == "Denied"
            && e.ActionOrEvent == "AuditTrailReadDenied"
            && e.ProfileId == "prof-003"
            && e.Path == AccessPath.Api);
    }

    [Fact]
    public async Task Authorized_audit_read_leaves_no_denial_trace()
    {
        var audit = new RecordingAccessAuditSink();
        var sut = new HostAuditReadAuthorization(audit, new FixedClock());

        var allowed = await sut.CanReadAuditTrailAsync(
            new AuditReadContext("prof-007", nameof(Role.P07_Admin), MissionScope: null), CancellationToken.None);

        Assert.True(allowed);
        Assert.DoesNotContain(audit.Entries, e => e.Outcome == "Denied");
    }

    private sealed class RecordingAccessAuditSink : IAccessAuditSink
    {
        public List<AccessAuditEntry> Entries { get; } = new();
        public void Record(AccessAuditEntry entry) => Entries.Add(entry);
    }

    private sealed class FixedClock : IClock
    {
        public DateTimeOffset UtcNow => new(2026, 7, 6, 12, 0, 0, TimeSpan.Zero);
    }
}
