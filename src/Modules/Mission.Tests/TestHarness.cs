using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Mission;
using EDataDoc.Modules.Mission.Application;
using EDataDoc.Modules.Mission.Domain;
using EDataDoc.Modules.Mission.Infrastructure;

namespace EDataDoc.Modules.Mission.Tests;

/// <summary>Double de test enregistrant les entrées d'audit BC-02 (adaptateur du port BC-10).</summary>
public sealed class RecordingMissionAuditSink : IMissionAuditSink
{
    public List<MissionAuditEntry> Entries { get; } = new();

    public void Record(MissionAuditEntry entry) => Entries.Add(entry);

    public bool Has(string evt, string outcome) =>
        Entries.Any(e => e.Event == evt && e.Outcome == outcome);

    public bool HasSecurityEvent(string detailContains) =>
        Entries.Any(e => e.Outcome == "Denied" && (e.Detail?.Contains(detailContains) ?? false));

    public bool HasDetail(string detailContains) =>
        Entries.Any(e => e.Detail?.Contains(detailContains) ?? false);
}

/// <summary>Horloge déterministe (horodatage serveur figé) — SEC-REQ-17.</summary>
public sealed class FakeClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 7, 2, 9, 0, 0, TimeSpan.Zero);
}

/// <summary>Double du port BC-01 : décrit l'état de provisioning des Engagements (R-ENG-04).</summary>
public sealed class FakeEngagementStateProvider : IEngagementStateProvider
{
    private readonly Dictionary<string, EngagementProvisioningContext> _ctx = new(StringComparer.Ordinal);

    /// <summary>Déclare un Engagement Approved provisionnable (avec classification héritée + réunions).</summary>
    public void Approve(string engagementId, ConfidentialityLevel confidentiality, params string[] meetings) =>
        _ctx[engagementId] = new EngagementProvisioningContext(true, confidentiality, meetings.ToList());

    /// <summary>Déclare un Engagement connu mais NON Approved (Pending/Declined) — provisioning interdit.</summary>
    public void NotApproved(string engagementId, ConfidentialityLevel confidentiality = ConfidentialityLevel.PublicInternal) =>
        _ctx[engagementId] = new EngagementProvisioningContext(false, confidentiality, new List<string>());

    public EngagementProvisioningContext? GetProvisioningContext(string engagementId) =>
        _ctx.TryGetValue(engagementId, out var c) ? c : null;
}

/// <summary>
/// Double du port BC-01 (ADR-037, R-MTG-03) : propagation des réunions de l'engagement à la mission au
/// provisioning. Enregistre les appels pour prouver que <c>MissionProvisioningService.Provision</c> DÉCLENCHE
/// la propagation DANS l'opération de provisioning.
/// </summary>
public sealed class FakeMissionMeetingPropagation : IMissionMeetingPropagation
{
    public List<(string EngagementId, string MissionId)> Calls { get; } = new();

    public void PropagateEngagementMeetings(string engagementId, string missionId) =>
        Calls.Add((engagementId, missionId));

    public bool Propagated(string engagementId) => Calls.Any(c => c.EngagementId == engagementId);
}

/// <summary>Double du port BC-08 : habilitations de confidentialité par (rôle, domaine) — R-ACC-04.</summary>
public sealed class FakeDomainConfidentialityPolicy : IDomainConfidentialityPolicy
{
    private readonly HashSet<(Role, LogisticsDomain)> _entitlements = new();

    /// <summary>Habilite un rôle sur un domaine (accès au contenu C3 de ce domaine).</summary>
    public void Entitle(Role role, LogisticsDomain domain) => _entitlements.Add((role, domain));

    public bool IsEntitled(Role role, LogisticsDomain domain, ConfidentialityLevel level)
    {
        // En dessous de C3, aucun cloisonnement de domaine (logistique générale visible des rôles opérationnels).
        if (level < ConfidentialityLevel.HighlyConfidential)
            return true;
        return _entitlements.Contains((role, domain));
    }
}

/// <summary>Double du port BC-08 : autorisation d'un profil sur une mission (R-ACC-02/04) — US-060/062.</summary>
public sealed class FakeMissionAccessPolicy : IMissionAccessPolicy
{
    private readonly HashSet<(string, string)> _authorized = new();

    /// <summary>Autorise un profil (par ProfileId) sur une mission (par MissionId).</summary>
    public void Authorize(string profileId, string missionId) => _authorized.Add((profileId, missionId));

    public bool IsAuthorizedOnMission(AccessProfile profile, MissionId missionId) =>
        _authorized.Contains((profile.ProfileId, missionId.Value));
}

/// <summary>
/// Double du port BC-05 (via host) : garde de transmission au SG (US-052). Configurable — par défaut AUTORISE
/// (les scénarios de cycle de vie non focalisés sécurité atteignent Delivered) ; on le bascule en BLOQUÉ pour
/// prouver que <c>MissionWorkspaceService.Transition</c> APPELLE la garde avant SignedOff → Delivered.
/// </summary>
public sealed class FakeTransmissionGuard : IMissionTransmissionGuard
{
    public MissionTransmissionVerdict Verdict { get; set; } = MissionTransmissionVerdict.Allow();
    public int CheckCount { get; private set; }
    public MissionId? LastMissionChecked { get; private set; }

    public MissionTransmissionVerdict CheckBeforeDelivery(AccessProfile actor, MissionId missionId)
    {
        CheckCount++;
        LastMissionChecked = missionId;
        return Verdict;
    }
}

/// <summary>Double du port BC-04 : aperçu in-app d'un Final Document (US-060).</summary>
public sealed class FakeFinalDocumentPreviewProvider : IFinalDocumentPreviewProvider
{
    private readonly Dictionary<(string, string), FinalDocumentPreview> _previews = new();

    /// <summary>Déclare un aperçu disponible pour (mission, doc). <paramref name="sourceOfTruth"/> = version faisant foi.</summary>
    public void SetPreview(string missionId, string finalDocId, bool sourceOfTruth = true) =>
        _previews[(missionId, finalDocId)] = new FinalDocumentPreview(
            finalDocId, $"Aperçu {finalDocId}", $"inapp://missions/{missionId}/documents/{finalDocId}", sourceOfTruth);

    public FinalDocumentPreview? GetPreview(MissionId missionId, string finalDocId) =>
        _previews.TryGetValue((missionId.Value, finalDocId), out var p) ? p : null;
}

/// <summary>Runner minimal : agrège les résultats, imprime un rapport, expose un code de sortie.</summary>
public sealed class TestRunner
{
    private int _passed;
    private int _failed;
    private string _section = "(global)";

    /// <summary>Nombre de scénarios en échec — consommé par le pont xUnit (dotnet test / CI TRX).</summary>
    public int FailedCount => _failed;
    /// <summary>Nombre de scénarios réussis — utile pour tracer la couverture sous xUnit.</summary>
    public int PassedCount => _passed;

    public void Section(string name)
    {
        _section = name;
        Console.WriteLine();
        Console.WriteLine($"== {name} ==");
    }

    public void Check(string scenario, bool condition)
    {
        if (condition)
        {
            _passed++;
            Console.WriteLine($"  [PASS] {scenario}");
        }
        else
        {
            _failed++;
            Console.WriteLine($"  [FAIL] {_section} :: {scenario}");
        }
    }

    public int Summary()
    {
        Console.WriteLine();
        Console.WriteLine($"---- Résultat : {_passed} PASS / {_failed} FAIL ----");
        return _failed == 0 ? 0 : 1;
    }
}

/// <summary>Fabrique de contexte de test : un MissionModule frais + doubles de tous les ports transverses.</summary>
public sealed class TestContext
{
    public RecordingMissionAuditSink Audit { get; } = new();
    public FakeClock Clock { get; } = new();
    public InMemoryMissionWorkspaceStore Store { get; } = new();
    public FakeEngagementStateProvider Engagements { get; } = new();
    public FakeDomainConfidentialityPolicy DomainPolicy { get; } = new();
    public FakeMissionAccessPolicy AccessPolicy { get; } = new();
    public FakeFinalDocumentPreviewProvider Previews { get; } = new();
    public FakeTransmissionGuard TransmissionGuard { get; } = new();
    public FakeMissionMeetingPropagation MeetingPropagation { get; } = new();
    public MissionModule Module { get; }

    public TestContext(int provisioningLimit = 100)
    {
        var throttle = new SlidingWindowProvisioningThrottle(Clock, maxPerWindow: provisioningLimit);
        Module = new MissionModule(
            Audit, Engagements, DomainPolicy, AccessPolicy, Previews,
            clock: Clock, store: Store, idFactory: new SequentialMissionIdFactory(),
            throttle: throttle, transmissionGuard: TransmissionGuard, meetingPropagation: MeetingPropagation);
    }

    /// <summary>Profil simulé (rôle + portée transverse). La portée fine est gérée par les ports d'accès.</summary>
    public static AccessProfile Profile(Role role) =>
        new(role.ToString(), role, PermissionScope.AllDepartmentsScope());

    /// <summary>
    /// Amorce un workspace DIRECTEMENT dans le store à un statut donné (au-delà de ce que le service expose :
    /// package/assemblage relèvent de BC-04). Sert les tests de US-021 (transitions) et US-060/062 (consultation).
    /// </summary>
    public MissionWorkspace SeedWorkspace(
        string missionId,
        string engagementId,
        ConfidentialityLevel confidentiality,
        MissionLifecycleStatus status,
        bool withPackage = false,
        string[]? finalDocs = null,
        bool packageSourceOfTruth = true,
        bool reportPopulated = false,
        string[]? inputRequests = null)
    {
        var w = MissionWorkspace.Provision(
            MissionId.Of(missionId), EngagementRef.Of(engagementId), confidentiality, $"REP-{missionId}");

        foreach (var r in inputRequests ?? Array.Empty<string>())
            w.AddInputRequestRef(r);

        // R-MIS-06 (IM8/W3) : marquer le package assemblé / lancer le sign-off exige un Mission Package. Pour
        // seeder un workspace À/AU-DELÀ de PackageAssembled, la traversée légale (AdvanceTo) requiert donc un
        // package. On l'assure automatiquement dès que le statut cible l'impose (sauf demande explicite inverse).
        var ensurePackage = withPackage || status >= MissionLifecycleStatus.PackageAssembled;
        if (ensurePackage)
        {
            var docs = (finalDocs ?? new[] { $"FD-{missionId}-1" }).Select(FinalDocumentRef.Of);
            var package = packageSourceOfTruth
                ? MissionPackage.Create(PackageId.Of($"PKG-{missionId}"), docs)
                : MissionPackage.Rehydrate(PackageId.Of($"PKG-{missionId}"), docs, isCurrentSourceOfTruth: false);
            w.SetPackage(package);
        }

        // Avance le statut par transitions légales successives jusqu'à la cible.
        AdvanceTo(w, status, reportPopulated);

        Store.Save(w);
        return w;
    }

    /// <summary>Fait avancer un workspace jusqu'au statut cible par la séquence légale (report renseigné si requis).</summary>
    private static void AdvanceTo(MissionWorkspace w, MissionLifecycleStatus target, bool reportPopulated)
    {
        // Le report « renseigné » est un état du workspace seedé (condition d'archivage R-MIS-03).
        if (reportPopulated)
            w.MarkReportPopulated();

        var sequence = new[]
        {
            MissionLifecycleStatus.InPreparation,
            MissionLifecycleStatus.PackageAssembled,
            MissionLifecycleStatus.AwaitingSignOff,
            MissionLifecycleStatus.SignedOff,
            MissionLifecycleStatus.Delivered,
            MissionLifecycleStatus.Executed,
            MissionLifecycleStatus.OutcomesCaptured,
            MissionLifecycleStatus.Archived,
        };
        foreach (var step in sequence)
        {
            if (w.Status == target) break;
            w.TransitionTo(step);
        }
    }
}
