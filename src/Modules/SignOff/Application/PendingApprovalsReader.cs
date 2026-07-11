using EDataDoc.Modules.SignOff.Application.Ports;
using EDataDoc.Modules.SignOff.Domain;

namespace EDataDoc.Modules.SignOff.Application;

/// <summary>
/// Ligne « Sign-off en attente de MA décision » (US-055). Read model minimal, SANS contenu documentaire :
/// il ne transporte que des identités et des méta non sensibles nécessaires au routage front vers le
/// <c>SignOffPanel</c> (<c>/missions/:MissionId/documents/:SignOffId/signoff</c>) et à l'affichage de la
/// progression « Étape k/n » (R-SGN-04). Aucun titre confidentiel : la cible n'est jamais dévoilée hors
/// portée (la liste elle-même est déjà filtrée par la garde d'autorisation, SEC-REQ-05).
/// </summary>
public sealed record PendingSignOffItem(
    string SignOffId,
    string TargetId,
    string Version,
    string MissionId,
    int CurrentStep,
    int Depth,
    string ConfidentialityCode);

/// <summary>
/// Service applicatif — <b>US-055 : lister les sign-offs en attente de la décision du profil courant</b>.
///
/// Lit les Sign-off encore OUVERTS (<c>Requested</c> | <c>InReview</c>, via
/// <see cref="ISignOffRepository.ListOpenAsync"/>) et ne conserve QUE ceux dont l'ÉTAPE COURANTE attend la
/// décision de l'acteur — en réutilisant EXACTEMENT la politique testée
/// <see cref="RoleBasedSignOffAuthorization.CanDecide"/> (déjà utilisée par le SignOffPanel serveur) :
/// rôle == approbateur de l'étape courante ET habilitation mission (SEC-REQ-05, R-SGN-04). Aucune règle
/// réécrite (ADR-001).
///
/// Non-divulgation (US-055 §Sécurité) : un rôle non-approbateur, ou une version à l'étape d'un AUTRE
/// approbateur, ou hors de la portée mission, est simplement EXCLU — la liste retournée est vide, jamais un
/// refus révélateur. La décision elle-même reste régie par US-051 (le serveur revalide l'habilitation au
/// moment du POST).
/// </summary>
public sealed class PendingApprovalsReader
{
    private readonly ISignOffRepository _repository;
    private readonly ISignOffAuthorization _authorization;

    public PendingApprovalsReader(ISignOffRepository repository, ISignOffAuthorization authorization)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _authorization = authorization ?? throw new ArgumentNullException(nameof(authorization));
    }

    /// <summary>
    /// Liste, pour l'acteur serveur, les sign-offs ouverts attendant SA décision à son étape courante
    /// (plus anciens d'abord, ordre fourni par le référentiel). Vide pour un non-approbateur (non-divulgation).
    /// </summary>
    public async Task<IReadOnlyList<PendingSignOffItem>> ForApproverAsync(ActorContext actor, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var open = await _repository.ListOpenAsync(ct);
        var pending = new List<PendingSignOffItem>(open.Count);
        foreach (var process in open)
        {
            // Réutilise la garde d'autorisation testée : rôle == approbateur de l'étape courante + mission.
            if (!_authorization.CanDecide(actor, process.Target, process.CurrentStep))
                continue;

            pending.Add(new PendingSignOffItem(
                process.SignOffId,
                process.Target.TargetId,
                process.Target.Version,
                process.Target.MissionId,
                process.CurrentStepIndex,
                process.Depth,
                process.Confidentiality.ToString()));
        }

        return pending;
    }
}
