using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Planning.Domain;
using EDataDoc.Modules.Planning.Infrastructure;

namespace EDataDoc.Modules.Planning.Application;

/// <summary>
/// Commande d'enregistrement d'une invitation d'engagement (US-011). Les champs sont bruts (issus du
/// formulaire) : la validation et la neutralisation sont faites par le domaine à la construction.
/// Aucun horodatage/auteur n'est pris du client (résolus serveur).
/// </summary>
public sealed record RegisterEngagementCommand
{
    public required string? Title { get; init; }
    public required EngagementType Type { get; init; }
    public required string? Country { get; init; }
    public required string? Location { get; init; }
    public required DateTimeOffset Start { get; init; }
    public required DateTimeOffset End { get; init; }

    /// <summary>
    /// Classification à la saisie (C0..C3) — US-011. Défaut FAIL-SAFE = le plus restrictif applicable
    /// (<see cref="ConfidentialityLevel.HighlyConfidential"/>, C3) : en l'absence de choix explicite, on ne
    /// retombe JAMAIS sur le niveau le moins restrictif (PublicInternal), ce qui exposerait par défaut un
    /// engagement potentiellement sensible (R-ACC-04, SEC-REQ-07). Le sur-classement est corrigeable à la
    /// baisse par une décision consciente de P05 ; la sous-exposition silencieuse ne l'est pas. Arbitré ADR-026.
    /// </summary>
    public ConfidentialityLevel Confidentiality { get; init; } = ConfidentialityLevel.HighlyConfidential;
}

/// <summary>
/// Service applicatif US-011 : enregistre une invitation en un <see cref="Engagement"/> Pending.
/// Autorisation SERVEUR (P05 seul), validation des entrées (R-ENG-01, ensemble fermé du type,
/// XSS neutralisé dans Title/Country/Location — SEC-REQ-19), journalisation de la création.
/// </summary>
public sealed class RegisterEngagementService
{
    private readonly IEngagementStore _store;
    private readonly IEngagementIdFactory _ids;
    private readonly IPlanningAuditSink _audit;
    private readonly IClock _clock;

    public RegisterEngagementService(
        IEngagementStore store, IEngagementIdFactory ids, IPlanningAuditSink audit, IClock clock)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _ids = ids ?? throw new ArgumentNullException(nameof(ids));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public PlanningResult<Engagement> Register(AccessProfile actor, RegisterEngagementCommand command)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        // 1. Autorisation serveur (refus par défaut) — US-011.
        if (!EngagementCommandPolicy.CanRegisterInvitation(actor.Role))
        {
            AuditDenied(actor, engagementId: null, "RegisterInvitation");
            return PlanningResult<Engagement>.Forbidden();
        }

        // 2. Construction + validation par le domaine (R-ENG-01, type fermé, neutralisation).
        Engagement engagement;
        try
        {
            var dates = DateRange.Create(command.Start, command.End);
            engagement = Engagement.Register(
                EngagementId.Of(_ids.NewId()),
                command.Title, command.Type, command.Country, command.Location,
                dates, command.Confidentiality);
        }
        catch (PlanningValidationException ex)
        {
            return PlanningResult<Engagement>.Invalid(ex.Field, ex.Message);
        }

        // 3. Persistance (état Erreur si indisponible ; la saisie n'est pas perdue côté client).
        try
        {
            _store.Save(engagement);
        }
        catch (EngagementStoreUnavailableException)
        {
            return PlanningResult<Engagement>.Unavailable();
        }

        _audit.Record(new PlanningAuditEntry(
            _clock.UtcNow, actor.ProfileId, "EngagementIdentified", engagement.Id.Value, "Recorded",
            Detail: $"Type={engagement.Type};Confidentiality={engagement.Confidentiality}"));

        return PlanningResult<Engagement>.Ok(engagement);
    }

    private void AuditDenied(AccessProfile actor, string? engagementId, string action) =>
        _audit.Record(new PlanningAuditEntry(
            _clock.UtcNow, actor.ProfileId, action, engagementId, "Denied", "SecurityEvent:Unauthorized"));
}
