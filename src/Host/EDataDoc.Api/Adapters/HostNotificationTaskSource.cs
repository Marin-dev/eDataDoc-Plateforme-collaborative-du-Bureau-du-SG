using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Planning;
using EDataDoc.Modules.Planning.Application;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.SignOff;
using Microsoft.Extensions.DependencyInjection;

namespace EDataDoc.Api.Adapters;

/// <summary>
/// BC-09 → BC-03 : source de tâches RÉELLE (US-007, contrat 2). Remplace <see cref="SeamNotificationTaskSource"/>
/// (qui renvoyait TOUJOURS vide → la file « Mes tâches » de l'accueil restait vide pour tous les profils).
///
/// INVARIANT (ADR-001) : cet adaptateur ne contient AUCUNE règle métier. Il COMPOSE des services propriétaires
/// DÉJÀ TESTÉS et projette leurs sorties dans le modèle transverse <see cref="NotificationTaskItem"/> attendu par
/// <c>DashboardReader</c> (qui applique, lui, le cloisonnement Department serveur — aucune confiance dans l'aval) :
/// <list type="bullet">
///   <item><b>Sign-offs en attente de MA décision</b> (BC-05) via <c>PendingApprovalsReader</c> (US-055) — déjà
///     filtré par la garde d'autorisation testée <c>RoleBasedSignOffAuthorization.CanDecide</c> : un
///     non-approbateur, ou une version à l'étape d'un autre approbateur, est EXCLU (liste vide, pas de refus
///     révélateur). Chaque item route vers le SignOffPanel de la cible exacte (Kind = "SignOffPending").</item>
///   <item><b>Invitations en attente de MA décision d'engagement</b> (BC-01) — engagements dont la décision est
///     encore <c>Pending</c>, VISIBLES par le profil (<c>CalendarVisibilityPolicy.CanSee</c>) ET que le rôle a le
///     droit de décider (<c>EngagementCommandPolicy.CanDecideEngagement</c>, DecideEngagement — P02). Aucune règle
///     réécrite ; réutilise les politiques testées. Kind = "EngagementDecision".</item>
/// </list>
///
/// Résolution PARESSEUSE des modules cibles (<see cref="IServiceProvider"/>) — même patron que
/// <see cref="HostSignOffGateway"/> — pour rompre tout cycle DI et ne capturer aucun service scoped. Borné
/// NonProduction par le composition root (le seam vide reste enregistré hors NonProduction). Store in-memory :
/// pas de contexte de synchronisation ASP.NET Core → <c>GetAwaiter().GetResult()</c> ne peut pas deadlocker
/// (cf. <see cref="HostSignOffGateway"/>).
/// </summary>
public sealed class HostNotificationTaskSource : INotificationTaskSource
{
    private readonly IServiceProvider _services;

    public HostNotificationTaskSource(IServiceProvider services) =>
        _services = services ?? throw new ArgumentNullException(nameof(services));

    public IReadOnlyList<NotificationTaskItem> ForProfile(string profileId)
    {
        if (string.IsNullOrWhiteSpace(profileId))
            return Array.Empty<NotificationTaskItem>();

        // Identité résolue SERVEUR (référentiel BC-08) — jamais un rôle/portée fourni par le client.
        var profiles = _services.GetRequiredService<IAccessProfileStore>();
        if (!profiles.TryGet(profileId, out var profile))
            return Array.Empty<NotificationTaskItem>();

        var items = new List<NotificationTaskItem>();

        AddPendingSignOffs(profile, items);
        AddPendingEngagementDecisions(profile, items);

        return items;
    }

    /// <summary>Sign-offs ouverts attendant la décision du profil (BC-05, US-055) — cloisonnés par la garde testée.</summary>
    private void AddPendingSignOffs(AccessProfile profile, List<NotificationTaskItem> items)
    {
        var signOff = _services.GetRequiredService<SignOffModule>();
        var actor = SignOffActorMapping.ToActor(profile);

        var pending = signOff.PendingApprovals.ForApproverAsync(actor).GetAwaiter().GetResult();
        foreach (var p in pending)
        {
            items.Add(new NotificationTaskItem(
                SourceId: p.SignOffId,                       // → route SignOffPanel (:docId == signOffId)
                Title: "Sign-off en attente",               // libellé non sensible (le titre C2/C3 n'est jamais rendu ici)
                Department: null,                            // portée mission (cloisonnement déjà appliqué par CanDecide)
                Classification: ParseConfidentiality(p.ConfidentialityCode),
                DueUtc: null,                                // pas d'échéance de sign-off au MVP
                Kind: "SignOffPending",
                MissionId: p.MissionId));
        }
    }

    /// <summary>Invitations en attente de la décision d'engagement du profil (BC-01, US-012) — décideur P02 seul.</summary>
    private void AddPendingEngagementDecisions(AccessProfile profile, List<NotificationTaskItem> items)
    {
        // Seul un rôle habilité à DÉCIDER (DecideEngagement) porte ces tâches. Refus par défaut : pour tout
        // autre rôle, la sous-source est vide (aucune fuite d'invitation, même visible au calendrier).
        if (!EngagementCommandPolicy.CanDecideEngagement(profile.Role))
            return;

        var planning = _services.GetRequiredService<PlanningModule>();
        foreach (var engagement in planning.Engagements.All())
        {
            // Encore à décider ET visible par le profil (cloisonnement calendaire C2/C3, R-ENG-03).
            if (!engagement.Decision.IsPending)
                continue;
            if (!planning.Visibility.CanSee(profile.Role, engagement.Confidentiality))
                continue;

            items.Add(new NotificationTaskItem(
                SourceId: engagement.Id.Value,               // → route /invitations/:id
                Title: "Invitation à décider",               // libellé non sensible (titre C2/C3 jamais rendu ici)
                Department: null,                            // portée mission
                Classification: engagement.Confidentiality,
                DueUtc: engagement.Dates.Start,              // échéance = date de l'événement (tri « à venir »)
                Kind: "EngagementDecision",
                MissionId: null));
        }
    }

    /// <summary>Le code (nom d'enum SignOffConfidentiality) partage les noms de <see cref="ConfidentialityLevel"/>.</summary>
    private static ConfidentialityLevel ParseConfidentiality(string code) =>
        Enum.TryParse<ConfidentialityLevel>(code, out var level) ? level : ConfidentialityLevel.PublicInternal;
}
