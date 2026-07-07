namespace EDataDoc.Modules.SignOff.Domain;

/// <summary>
/// Aggregate racine <b>SignOff</b> (BC-05 — Approval &amp; Sign-off, Core). Nommé
/// <see cref="SignOffProcess"/> en code pour éviter la collision avec le segment de namespace
/// <c>…SignOff</c> (même convention que le module Audit dont l'aggregate est <c>AuditEvent</c>).
/// Il représente l'instance de Sign-off d'une cible versionnée exacte.
///
/// Porte la machine à états et les invariants **critiques pour l'audit** (domain-model.md §BC-05) :
/// <list type="bullet">
///   <item><b>R-SGN-01</b> : une version ne peut être transmise au SG sans un Sign-off <c>Approved</c>
///     sur **cette version exacte** (garde exposée à BC-02 via le service de transmission).</item>
///   <item><b>R-SGN-02</b> : chaque décision est un <see cref="ApprovalDecision"/> **immuable**
///     (approbateur / horodatage serveur / version) — append-only.</item>
///   <item><b>R-SGN-03</b> : après <c>ChangesRequested</c> ou <c>Rejected</c>, le Sign-off est
///     **terminal pour cette version** ; une nouvelle version exige un **nouveau** Sign-off
///     (aucune réutilisation — appliqué en créant un Sign-off distinct par cible versionnée).</item>
///   <item><b>R-SGN-04</b> : profondeur **1..N** configurable ; l'approbation d'une étape non
///     finale ouvre l'étape k+1 sans quitter <c>InReview</c>.</item>
/// </list>
///
/// L'aggregate est **auto-suffisant** : il refuse toute transition illégale (levée
/// <see cref="SignOffStateException"/>), indépendamment de l'UI. L'autorisation (qui peut décider
/// l'étape) est vérifiée **en amont** par le service applicatif via la garde d'accès serveur ;
/// l'aggregate garantit néanmoins la cohérence rôle-étape en validant le rôle décideur contre
/// l'étape courante.
/// </summary>
public sealed class SignOffProcess
{
    private readonly List<SignOffStep> _steps;
    private readonly List<ApprovalDecision> _decisions = new();
    private readonly List<ISignOffDomainEvent> _domainEvents = new();

    public string SignOffId { get; }
    public SignOffTarget Target { get; }
    public SignOffConfidentiality Confidentiality { get; }
    public SignOffState State { get; private set; }

    /// <summary>Étape courante 1-based (« Étape k/n »). Vaut 1 dès la création (R-SGN-04).</summary>
    public int CurrentStepIndex { get; private set; }

    /// <summary>Profondeur configurée (n) — nombre d'étapes d'approbation avant transmission.</summary>
    public int Depth => _steps.Count;

    public IReadOnlyList<SignOffStep> Steps => _steps;
    public IReadOnlyList<ApprovalDecision> Decisions => _decisions;
    public IReadOnlyList<ISignOffDomainEvent> DomainEvents => _domainEvents;

    private SignOffProcess(
        string signOffId,
        SignOffTarget target,
        SignOffConfidentiality confidentiality,
        IReadOnlyList<SignOffStep> steps)
    {
        SignOffId = signOffId;
        Target = target;
        Confidentiality = confidentiality;
        _steps = steps.ToList();
        State = SignOffState.Requested;
        CurrentStepIndex = 1;
    }

    /// <summary>
    /// Crée un Sign-off au statut <c>Requested</c> sur une cible = <c>FinalDocId@version</c> ou
    /// <c>MissionPackage@version</c> (US-050). La version soumise est réputée **figée** (R-FIN-04,
    /// vérifiée en amont). La profondeur (steps) provient de la configuration (R-SGN-04) et doit
    /// comporter **au moins une étape** (invariant : jamais 0 approbation, US-092).
    /// </summary>
    public static SignOffProcess Request(
        string signOffId,
        SignOffTarget target,
        SignOffConfidentiality confidentiality,
        IReadOnlyList<SignOffStep> steps,
        string requestedByProfileId)
    {
        if (string.IsNullOrWhiteSpace(signOffId))
            throw new SignOffValidationException("L'identifiant du Sign-off est obligatoire.");
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(steps);
        if (steps.Count < 1)
            throw new SignOffValidationException("Un Sign-off exige au moins une étape d'approbation (jamais 0, US-092).");
        for (var i = 0; i < steps.Count; i++)
        {
            if (steps[i].Index != i + 1)
                throw new SignOffValidationException("Les étapes de Sign-off doivent être numérotées 1..n dans l'ordre.");
        }
        if (string.IsNullOrWhiteSpace(requestedByProfileId))
            throw new SignOffValidationException("L'identité du demandeur (serveur) est obligatoire.");

        var signOff = new SignOffProcess(signOffId.Trim(), target, confidentiality, steps);
        signOff._domainEvents.Add(new ApprovalRequested(target, requestedByProfileId.Trim()));
        return signOff;
    }

    /// <summary>Ouvre la revue : <c>Requested</c> → <c>InReview</c>. Idempotent si déjà en revue.</summary>
    public void StartReview()
    {
        if (State == SignOffState.InReview) return;
        if (State != SignOffState.Requested)
            throw new SignOffStateException($"La revue ne peut être ouverte que depuis 'Requested' (état actuel : {State}).");

        State = SignOffState.InReview;
    }

    /// <summary>Étape courante du workflow (R-SGN-04).</summary>
    public SignOffStep CurrentStep => _steps[CurrentStepIndex - 1];

    /// <summary>Vrai si l'étape courante est la dernière (son approbation rend le package transmissible).</summary>
    public bool IsFinalStep => CurrentStepIndex >= _steps.Count;

    /// <summary>
    /// Enregistre une décision d'approbation sur l'étape courante (US-051). Décision **immuable**,
    /// horodatée serveur. Une décision ne peut être prise que depuis <c>InReview</c> (invariant).
    /// Le <paramref name="serverNow"/> provient de l'horloge serveur (AB-09).
    ///
    /// Effets par verdict :
    /// <list type="bullet">
    ///   <item><b>approve</b> étape non finale → ouvre l'étape k+1 (reste <c>InReview</c>).</item>
    ///   <item><b>approve</b> étape finale → <c>Approved</c> (terminal), émet
    ///     <see cref="PackageReadyForTransmission"/> (R-SGN-01).</item>
    ///   <item><b>requestChanges</b> → <c>ChangesRequested</c> (retour BC-02 InPreparation, R-SGN-03).</item>
    ///   <item><b>reject</b> → <c>Rejected</c>.</item>
    /// </list>
    /// </summary>
    public ApprovalDecision Decide(
        string approverId,
        string approverRole,
        ApprovalVerdict verdict,
        string? comment,
        DateTimeOffset serverNow)
    {
        if (State != SignOffState.InReview)
            throw new SignOffStateException($"Une décision ne peut être prise que depuis 'InReview' (état actuel : {State}).");

        // Cohérence rôle-étape : le rôle décideur doit correspondre au rôle attendu de l'étape courante.
        // (L'habilitation nominative — profil/mission — est vérifiée en amont par la garde d'accès serveur.)
        if (!string.Equals(approverRole?.Trim(), CurrentStep.RequiredApproverRole, StringComparison.Ordinal))
            throw new SignOffAuthorizationException(
                $"Le rôle '{approverRole}' n'est pas habilité à décider l'étape {CurrentStepIndex} (attendu : {CurrentStep.RequiredApproverRole}).");

        var decision = ApprovalDecision.Create(
            approverId, approverRole!, CurrentStepIndex, verdict, Target.Version, serverNow, comment);
        _decisions.Add(decision); // append-only (R-SGN-02)

        switch (verdict)
        {
            case ApprovalVerdict.Approve:
                if (IsFinalStep)
                {
                    State = SignOffState.Approved; // terminal (R-SGN-01/02), lié à la version figée
                    _domainEvents.Add(new ApprovalGranted(Target, decision));
                    _domainEvents.Add(new PackageReadyForTransmission(Target, decision));
                }
                else
                {
                    CurrentStepIndex++; // ouvre l'étape suivante, reste InReview (R-SGN-04)
                    _domainEvents.Add(new ApprovalGranted(Target, decision));
                }
                break;

            case ApprovalVerdict.RequestChanges:
                State = SignOffState.ChangesRequested; // terminal pour cette version (R-SGN-03)
                _domainEvents.Add(new ChangesRequested(Target, decision));
                break;

            case ApprovalVerdict.Reject:
                State = SignOffState.Rejected; // terminal pour cette version
                _domainEvents.Add(new ApprovalRejected(Target, decision));
                break;

            default:
                throw new SignOffValidationException($"Verdict inconnu : {verdict}.");
        }

        return decision;
    }

    /// <summary>Vrai si ce Sign-off approuve la version exacte demandée (support garde R-SGN-01 / US-052).</summary>
    public bool ApprovesExactVersion(SignOffTarget requested)
    {
        ArgumentNullException.ThrowIfNull(requested);
        return State == SignOffState.Approved
            && Target.Kind == requested.Kind
            && string.Equals(Target.TargetId, requested.TargetId, StringComparison.Ordinal)
            && string.Equals(Target.Version, requested.Version, StringComparison.Ordinal);
    }

    /// <summary>Vide la file d'événements de domaine après dispatch (audit/notify/cross-BC).</summary>
    public IReadOnlyList<ISignOffDomainEvent> DequeueDomainEvents()
    {
        var drained = _domainEvents.ToList();
        _domainEvents.Clear();
        return drained;
    }

    /// <summary>Reconstruction depuis la persistance (jamais de mutation d'une décision existante).</summary>
    public static SignOffProcess Rehydrate(
        string signOffId,
        SignOffTarget target,
        SignOffConfidentiality confidentiality,
        IReadOnlyList<SignOffStep> steps,
        SignOffState state,
        int currentStepIndex,
        IEnumerable<ApprovalDecision> decisions)
    {
        var s = new SignOffProcess(signOffId, target, confidentiality, steps)
        {
            State = state,
            CurrentStepIndex = currentStepIndex,
        };
        s._decisions.AddRange(decisions);
        s._domainEvents.Clear();
        return s;
    }
}
