using EDataDoc.Modules.Requests.Domain;

namespace EDataDoc.Modules.Requests.Application;

/// <summary>Couple (demande, draft) localisé dans le référentiel — usage interne aux services d'écriture.</summary>
public sealed record LocatedDraft(InputRequest Request, DraftDocument Draft);

/// <summary>
/// Localise un <see cref="DraftDocument"/> par son identité à travers le référentiel non filtré.
/// Le résultat est TOUJOURS confronté au périmètre par le service appelant (R-INP-06, anti-IDOR) :
/// un identifiant hors périmètre ne doit jamais révéler l'existence de la ressource (non-divulgation).
/// </summary>
public static class RequestsLocator
{
    public static LocatedDraft? FindDraft(IInputRequestStore store, DraftId draftId)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(draftId);
        foreach (var request in store.All())
        {
            var draft = request.DraftById(draftId);
            if (draft is not null)
                return new LocatedDraft(request, draft);
        }
        return null;
    }
}
