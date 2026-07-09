using EDataDoc.Modules.Documents.Application;
using EDataDoc.Modules.Documents.Domain;
using EDataDoc.Modules.Requests;
using EDataDoc.Modules.Requests.Domain;

namespace EDataDoc.Api.Adapters;

/// <summary>
/// US-045 (ADR-030 §Contrat 5.2) — Prise inter-BC RÉELLE BC-03 → BC-04 pour l'APERÇU structuré : projette le
/// TEXTE inline déjà stocké et neutralisé d'une Contribution BC-03 (langage publié
/// <see cref="ContributionContent"/>) consommé par l'aperçu (US-045). In-process (monolithe modulaire,
/// ADR-001/012 §2) : référence par IDENTITÉ seule, aucune FK inter-modules, AUCUNE logique métier ajoutée.
///
/// À la différence de <see cref="HostContributionCatalog"/> (qui n'expose que les Contributions retenables
/// R-CON-03 pour l'assemblage), ce fournisseur lit le texte d'une Contribution DÉJÀ référencée comme SOURCE
/// d'une version consolidée figée — indépendamment de sa sélectabilité courante (la version est immuable :
/// son contenu doit rester lisible même si la contribution a été rendue non sélectionnable depuis). Le
/// cloisonnement/l'autorisation restent appliqués EN AMONT par le <see cref="StructuredPreviewReader"/>
/// (garde de lecture serveur sur la version) ; ici on ne fait que TRADUIRE le texte inline déjà neutralisé —
/// AUCUN contenu binaire n'est récupéré (le seam binaire M365 reste post-MVP).
/// </summary>
public sealed class HostContributionTextProvider : IContributionTextProvider
{
    private readonly RequestsModule _requests;

    public HostContributionTextProvider(RequestsModule requests) =>
        _requests = requests ?? throw new ArgumentNullException(nameof(requests));

    public bool TryGet(ContributionRef id, out ContributionContent content)
    {
        ArgumentNullException.ThrowIfNull(id);

        foreach (var contribution in _requests.Contributions.All())
        {
            if (!string.Equals(contribution.Id.Value, id.Value, StringComparison.Ordinal))
                continue;

            // Libellé du deliverable résolu via l'InputRequest porteur (identité seule) — best-effort.
            string? deliverableLabel = null;
            if (_requests.Requests.TryGet(contribution.RequestId, out var request))
                deliverableLabel = request.Deliverables;

            // SubmittedContentRef = texte inline déjà neutralisé côté BC-03 (SEC-REQ-19). Transporté INERTE ;
            // l'échappement anti-injection est appliqué AU SINK au rendu (ADR-013).
            content = new ContributionContent(contribution.SubmittedContentRef, contribution.Department.Code, deliverableLabel);
            return true;
        }

        content = null!;
        return false;
    }
}
