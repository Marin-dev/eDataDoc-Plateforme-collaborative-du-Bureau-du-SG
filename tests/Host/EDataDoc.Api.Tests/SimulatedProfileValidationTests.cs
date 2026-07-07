using Edatadoc.Access;
using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Api.Adapters;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace EDataDoc.Api.Tests;

/// <summary>
/// US-001 AC3 négatif (R-AUDIT-08) — Un code de profil simulé EXPLICITEMENT fourni mais inconnu/malformé
/// ne retombe PLUS silencieusement sur le défaut P03 : il est REFUSÉ (403 neutre) et JOURNALISÉ avant tout
/// endpoint. Le comportement LÉGITIME (cookie absent → défaut ; codes valides P01..P07 + alias P04) est intact.
/// </summary>
public sealed class SimulatedProfileValidationTests
{
    // --------- Cœur pur de la règle (IsClaimedProfileInvalid) : sûr sans HttpContext. -----------------

    [Fact]
    public void Absent_cookie_is_not_invalid_legitimate_initial_session()
    {
        var profiles = NewAccessModule().Profiles;
        Assert.False(HostRequestsProfileResolver.IsClaimedProfileInvalid(null, profiles, out _));
        Assert.False(HostRequestsProfileResolver.IsClaimedProfileInvalid("", profiles, out _));
        Assert.False(HostRequestsProfileResolver.IsClaimedProfileInvalid("   ", profiles, out _));
    }

    [Fact]
    public void Valid_profile_codes_including_the_p04_alias_are_not_invalid()
    {
        var profiles = NewAccessModule().Profiles;
        Assert.False(HostRequestsProfileResolver.IsClaimedProfileInvalid("P03", profiles, out _));
        Assert.False(HostRequestsProfileResolver.IsClaimedProfileInvalid("P05", profiles, out _));
        Assert.False(HostRequestsProfileResolver.IsClaimedProfileInvalid("P07", profiles, out _));
        // Alias front P04 → profil Department concret P04-FIN (cloisonnement) : reste légitime.
        Assert.False(HostRequestsProfileResolver.IsClaimedProfileInvalid("P04", profiles, out _));
    }

    [Fact]
    public void Explicit_unknown_or_malformed_code_is_invalid_and_surfaces_the_claimed_code()
    {
        var profiles = NewAccessModule().Profiles;

        Assert.True(HostRequestsProfileResolver.IsClaimedProfileInvalid("P99-GHOST", profiles, out var ghost));
        Assert.Equal("P99-GHOST", ghost);

        Assert.True(HostRequestsProfileResolver.IsClaimedProfileInvalid("<script>", profiles, out var malformed));
        Assert.Equal("<script>", malformed);
    }

    // --------- Garde HTTP (middleware) sur le chemin vif /api : refus + audit. -------------------------

    [Fact]
    public async Task Explicit_invalid_cookie_on_api_path_is_refused_and_journaled()
    {
        var profiles = NewAccessModule().Profiles;
        var audit = new RecordingAccessAuditSink();
        var nextCalled = false;
        var mw = new SimulatedProfileValidationMiddleware(_ => { nextCalled = true; return Task.CompletedTask; });

        var ctx = ApiContextWithCookie("/api/v1/request-centre", "P99-GHOST");
        await mw.InvokeAsync(ctx, profiles, audit, new FixedClock());

        Assert.False(nextCalled); // pipeline court-circuité
        Assert.Equal(StatusCodes.Status403Forbidden, ctx.Response.StatusCode);
        Assert.Contains(audit.Entries, e =>
            e.Outcome == "Denied"
            && e.ActionOrEvent == "SimulatedProfileRejected"
            && e.ProfileId == "P99-GHOST"
            && e.Path == AccessPath.Api);
    }

    [Fact]
    public async Task Valid_cookie_on_api_path_passes_through_without_denial()
    {
        var profiles = NewAccessModule().Profiles;
        var audit = new RecordingAccessAuditSink();
        var nextCalled = false;
        var mw = new SimulatedProfileValidationMiddleware(_ => { nextCalled = true; return Task.CompletedTask; });

        var ctx = ApiContextWithCookie("/api/v1/request-centre", "P03");
        await mw.InvokeAsync(ctx, profiles, audit, new FixedClock());

        Assert.True(nextCalled);
        Assert.NotEqual(StatusCodes.Status403Forbidden, ctx.Response.StatusCode);
        Assert.DoesNotContain(audit.Entries, e => e.Outcome == "Denied");
    }

    [Fact]
    public async Task Absent_cookie_on_api_path_passes_through_initial_session()
    {
        var profiles = NewAccessModule().Profiles;
        var audit = new RecordingAccessAuditSink();
        var nextCalled = false;
        var mw = new SimulatedProfileValidationMiddleware(_ => { nextCalled = true; return Task.CompletedTask; });

        var ctx = new DefaultHttpContext();
        ctx.Request.Path = "/api/v1/request-centre";
        await mw.InvokeAsync(ctx, profiles, audit, new FixedClock());

        Assert.True(nextCalled);
        Assert.DoesNotContain(audit.Entries, e => e.Outcome == "Denied");
    }

    [Fact]
    public async Task Invalid_cookie_on_non_api_path_is_not_guarded()
    {
        var profiles = NewAccessModule().Profiles;
        var audit = new RecordingAccessAuditSink();
        var nextCalled = false;
        var mw = new SimulatedProfileValidationMiddleware(_ => { nextCalled = true; return Task.CompletedTask; });

        var ctx = ApiContextWithCookie("/health", "P99-GHOST");
        await mw.InvokeAsync(ctx, profiles, audit, new FixedClock());

        Assert.True(nextCalled); // /health n'est pas gardé (aucune identité métier)
        Assert.DoesNotContain(audit.Entries, e => e.Outcome == "Denied");
    }

    private static DefaultHttpContext ApiContextWithCookie(string path, string simProfile)
    {
        var ctx = new DefaultHttpContext();
        ctx.Request.Path = path;
        ctx.Request.Headers["Cookie"] = $"x-sim-profile={simProfile}";
        return ctx;
    }

    private static AccessModule NewAccessModule() =>
        new(new RecordingAccessAuditSink(), new FixedNonProductionEnvironment());

    private sealed class RecordingAccessAuditSink : IAccessAuditSink
    {
        public List<AccessAuditEntry> Entries { get; } = new();
        public void Record(AccessAuditEntry entry) => Entries.Add(entry);
    }

    private sealed class FixedClock : IClock
    {
        public DateTimeOffset UtcNow => new(2026, 7, 6, 12, 0, 0, TimeSpan.Zero);
    }

    private sealed class FixedNonProductionEnvironment : ISystemEnvironment
    {
        public EnvironmentKind Resolve() => EnvironmentKind.NonProduction;
    }
}
