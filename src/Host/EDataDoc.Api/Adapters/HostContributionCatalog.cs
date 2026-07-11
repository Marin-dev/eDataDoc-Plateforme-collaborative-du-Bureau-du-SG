using EDataDoc.Modules.Documents.Application;
using EDataDoc.Modules.Documents.Domain;
using EDataDoc.Modules.Requests;
using EDataDoc.Modules.Requests.Domain;
using RequestsMissionRef = EDataDoc.Modules.Requests.Domain.MissionRef;
using DocumentsMissionRef = EDataDoc.Modules.Documents.Domain.MissionRef;

namespace EDataDoc.Api.Adapters;

/// <summary>
///  CORRECTIF D'INTÉGRATION G5/F2 — Prise inter-BC RÉELLE BC-03 → BC-04 (remplace le seam vide
///  <c>SeamContributionCatalog</c>). Projette les <see cref="Contribution"/> BC-03 déjà testées vers le
///  langage publié <see cref="ContributionDescriptor"/> consommé par BC-04 (assemblage US-041). In-process
///  (monolithe modulaire, ADR-001/012 §2) : référence par IDENTITÉ seule, aucune FK inter-modules, AUCUNE
///  logique métier ajoutée — on ne fait que TRADUIRE une projection déjà cloisonnée par BC-03.
///
///  INVARIANT (non-divulgation, R-INP-06) : le catalogue n'expose QUE les Contributions <c>Submitted</c> ET
///  <c>SelectableForAssembly</c> (R-CON-03). Le cloisonnement Department a déjà été appliqué à la soumission
///  côté BC-03 ; BC-04 revalide seulement la conformité R-CON-03 à l'assemblage. La correspondance
///  mission ↔ contribution est résolue via l'InputRequest porteur (identité seule).
/// </summary>
public sealed class HostContributionCatalog : IContributionCatalog
{
    // Préfixe des candidats d'assemblage issus d'un contenu RÉUTILISÉ (US-082). Le ContributionRef encode la
    // mission cible ET l'entrée source (provenance) pour permettre la revalidation par identité à l'assemblage
    // (TryGet ne reçoit qu'un ref, pas la mission). Forme : "reused:<missionId>:<entryId>".
    private const string ReusedRefPrefix = "reused:";

    private readonly RequestsModule _requests;
    private readonly ReusedContentStore _reused;

    public HostContributionCatalog(RequestsModule requests, ReusedContentStore reused)
    {
        _requests = requests ?? throw new ArgumentNullException(nameof(requests));
        _reused = reused ?? throw new ArgumentNullException(nameof(reused));
    }

    /// <summary>
    /// Candidats d'assemblage retenables pour une mission (R-CON-03) : les Contributions BC-03 soumises et
    /// sélectionnables, ET les contenus RÉUTILISÉS depuis le Knowledge Centre insérés dans cette mission (US-082).
    /// </summary>
    public IReadOnlyList<ContributionDescriptor> ForMission(DocumentsMissionRef mission)
    {
        ArgumentNullException.ThrowIfNull(mission);

        var result = new List<ContributionDescriptor>();
        foreach (var contribution in _requests.Contributions.All())
        {
            if (!contribution.SelectableForAssembly)                       // R-CON-03 : uniquement sélectionnable
                continue;
            if (!TryResolveMission(contribution.RequestId, out var missionId, out var deliverableLabel))
                continue;
            if (!string.Equals(missionId, mission.Value, StringComparison.Ordinal))
                continue;

            result.Add(ToDescriptor(contribution, deliverableLabel));
        }

        // Contenus réutilisés (US-082) insérés dans cette mission → candidats d'assemblage sélectionnables.
        foreach (var link in _reused.ForMission(mission.Value))
            result.Add(ToReusedDescriptor(link));

        return result;
    }

    /// <summary>Résout un descripteur par identité (revalidation R-CON-03 à l'assemblage US-041).</summary>
    public bool TryGet(ContributionRef id, out ContributionDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(id);

        // Candidat issu d'un contenu réutilisé (US-082) : résolu depuis le référentiel des liens réutilisés.
        if (id.Value.StartsWith(ReusedRefPrefix, StringComparison.Ordinal))
        {
            if (TryDecodeReusedRef(id.Value, out var missionId, out var entryId)
                && _reused.TryGet(missionId, entryId, out var link))
            {
                descriptor = ToReusedDescriptor(link);
                return true;
            }
            descriptor = null!;
            return false;
        }

        foreach (var contribution in _requests.Contributions.All())
        {
            if (!string.Equals(contribution.Id.Value, id.Value, StringComparison.Ordinal))
                continue;
            if (!contribution.SelectableForAssembly)
                break; // présente mais non sélectionnable → non consommable (l'assemblage refusera R-CON-03)

            TryResolveMission(contribution.RequestId, out _, out var deliverableLabel);
            descriptor = ToDescriptor(contribution, deliverableLabel);
            return true;
        }

        descriptor = null!;
        return false;
    }

    /// <summary>
    /// Projette un contenu réutilisé (US-082) en candidat d'assemblage sélectionnable (langage publié BC-04).
    /// Le contenu réutilisé est traité comme <c>Submitted</c> et <c>SelectableForAssembly</c> (déjà curé et
    /// autorisé par la garde de réemploi). Sa classification héritée et son cloisonnement Department sont
    /// conservés (garde de niveau à l'assemblage).
    ///
    /// E5 (T-E5-KNOWLEDGE-CONTENT-READ) : le <c>ContentRef</c> porte désormais le CONTENU TEXTE RÉEL de l'entrée
    /// source (<see cref="ReusedContentLink.Body"/>) quand il est disponible — le candidat d'assemblage réutilisé
    /// est PARLANT (le vrai texte, pas seulement le titre). À défaut de corps, on retombe sur la référence de
    /// provenance (reusedFrom) — jamais de perte de traçabilité. Texte INERTE (échappé au sink de sortie, ADR-013).
    /// </summary>
    private static ContributionDescriptor ToReusedDescriptor(ReusedContentLink link) =>
        new(
            ContributionRef.Of($"{ReusedRefPrefix}{link.TargetMissionId}:{link.SourceEntryId}"),
            link.DepartmentCode ?? string.Empty,
            link.Classification,
            Submitted: true,
            SelectableForAssembly: true,
            DeliverableType: null,                                         // pas de type imposé (contenu curé libre)
            DeliverableLabel: link.Title,
            string.IsNullOrWhiteSpace(link.Body) ? link.ContentRef : link.Body!);

    /// <summary>Décode un ContributionRef réutilisé "reused:&lt;missionId&gt;:&lt;entryId&gt;" en ses deux identités.</summary>
    private static bool TryDecodeReusedRef(string value, out string missionId, out string entryId)
    {
        missionId = string.Empty;
        entryId = string.Empty;
        var body = value[ReusedRefPrefix.Length..];
        var sep = body.IndexOf(':');
        if (sep <= 0 || sep >= body.Length - 1)
            return false;
        missionId = body[..sep];
        entryId = body[(sep + 1)..];
        return true;
    }

    private bool TryResolveMission(RequestId requestId, out string? missionId, out string? deliverableLabel)
    {
        missionId = null;
        deliverableLabel = null;
        if (!_requests.Requests.TryGet(requestId, out var request))
            return false;
        missionId = request.Mission?.Value;
        deliverableLabel = request.Deliverables;
        return missionId is not null;
    }

    private static ContributionDescriptor ToDescriptor(Contribution contribution, string? deliverableLabel) =>
        new(
            ContributionRef.Of(contribution.Id.Value),
            contribution.Department.Code,
            contribution.Classification,
            Submitted: true,                                              // présence dans le store = Submitted (R-CON-01)
            contribution.SelectableForAssembly,
            MapDeliverableType(deliverableLabel),
            deliverableLabel,
            contribution.SubmittedContentRef);

    /// <summary>
    /// Corrélation best-effort du deliverable BC-03 (texte libre) vers le VO fermé <see cref="DocumentType"/>
    /// de BC-04 (aucun mapping n'existe côté domaine — BC-03 stocke un libellé libre). Sert UNIQUEMENT le
    /// filtrage de LISTE par type à la consolidation (US-040) ; l'assemblage (US-041) prend son type de la
    /// commande, jamais de cette corrélation. Non résolu → <c>null</c> (aucune invention de type).
    /// </summary>
    private static DocumentType? MapDeliverableType(string? deliverable)
    {
        if (string.IsNullOrWhiteSpace(deliverable))
            return null;
        var text = deliverable.ToLowerInvariant();
        if (text.Contains("brief")) return DocumentType.BriefingNote;
        if (text.Contains("discours") || text.Contains("speech")) return DocumentType.Speech;
        if (text.Contains("langage") || text.Contains("talking")) return DocumentType.TalkingPoints;
        if (text.Contains("enjeu") || text.Contains("key issue") || text.Contains("points clés")) return DocumentType.KeyIssues;
        if (text.Contains("contexte") || text.Contains("context")) return DocumentType.ContextDocument;
        if (text.Contains("biograph")) return DocumentType.Biography;
        return null;
    }
}
