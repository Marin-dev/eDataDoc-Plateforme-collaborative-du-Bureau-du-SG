using EDataDoc.Modules.Audit.Domain;
using Xunit;

namespace EDataDoc.Modules.Audit.Tests.Domain;

/// <summary>L1 — invariants du domaine de l'entrée d'audit (US-004).</summary>
public sealed class AuditEventTests
{
    private static ActorRef Actor() => ActorRef.FromTrustedContext("prof-007", "P07", "Admin audit");
    private static AuditTargetRef Target() => AuditTargetRef.Create("Mission", "M-123", "v3");

    [Fact]
    public void Create_valid_event_carries_server_timestamps_and_is_readonly()
    {
        var occurred = DateTimeOffset.Parse("2026-07-02T10:00:00Z");
        var recorded = DateTimeOffset.Parse("2026-07-02T10:00:01Z");

        var e = AuditEvent.Create(
            Guid.NewGuid(), "mission-M-123-status-v3", AuditEventType.MissionStatusChanged,
            Actor(), Target(), occurred, recorded, "Statut mission -> SignedOff");

        Assert.Equal(occurred, e.OccurredAt);
        Assert.Equal(recorded, e.RecordedAt);
        Assert.Equal("MissionStatusChanged", e.EventType.Code);
        Assert.Equal("M-123", e.Target.TargetId);
        Assert.Equal("v3", e.Target.Version);

        // SEC-REQ-15 : aucune API de mutation exposée (garantie de compilation).
        Assert.DoesNotContain(
            typeof(AuditEvent).GetMethods(),
            m => m.Name.StartsWith("Set") || m.Name is "Update" or "Delete" or "Modify");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_rejects_missing_idempotency_key(string key)
    {
        Assert.Throws<AuditValidationException>(() => AuditEvent.Create(
            Guid.NewGuid(), key, AuditEventType.ApprovalGranted,
            Actor(), Target(), DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "x"));
    }

    [Fact]
    public void Create_rejects_empty_event_id()
    {
        Assert.Throws<AuditValidationException>(() => AuditEvent.Create(
            Guid.Empty, "k", AuditEventType.ApprovalGranted,
            Actor(), Target(), DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "x"));
    }

    [Fact]
    public void Create_rejects_oversized_summary_to_prevent_sensitive_content_leak_SEC_REQ_18()
    {
        var tooLong = new string('a', AuditEvent.MaxSummaryLength + 1);

        var ex = Assert.Throws<AuditValidationException>(() => AuditEvent.Create(
            Guid.NewGuid(), "k", AuditEventType.ApprovalGranted,
            Actor(), Target(), DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, tooLong));

        Assert.Contains("SEC-REQ-18", ex.Message);
    }

    [Fact]
    public void Actor_requires_server_resolved_identity_and_role_AB_09()
    {
        Assert.Throws<AuditValidationException>(() => ActorRef.FromTrustedContext("", "P07"));
        Assert.Throws<AuditValidationException>(() => ActorRef.FromTrustedContext("prof-007", ""));
    }

    [Fact]
    public void Target_requires_type_and_id()
    {
        Assert.Throws<AuditValidationException>(() => AuditTargetRef.Create("", "id"));
        Assert.Throws<AuditValidationException>(() => AuditTargetRef.Create("Mission", ""));
    }

    [Fact]
    public void EventType_FromCode_rejects_unknown_type()
    {
        Assert.Throws<AuditValidationException>(() => AuditEventType.FromCode("NotARealEvent"));
        Assert.Equal(AuditEventType.ApprovalGranted, AuditEventType.FromCode("ApprovalGranted"));
    }
}
