using Edatadoc.Access.Domain;
using EDataDoc.Modules.Search.Domain;

namespace EDataDoc.Modules.Search.Application;

/// <summary>
/// Projection d'un résultat AUTORISÉ renvoyée au client (US-080 / écran 12). Ne contient QUE des
/// métadonnées de visibilité déjà validées par le filtre serveur : type, titre, Department, niveau de
/// confidentialité, référence de mission. Aucun extrait de contenu (R-SRC-01 / SEC-REQ-10). Une entrée
/// hors périmètre n'est jamais projetée — elle n'existe pas dans la liste renvoyée (AB-06).
/// </summary>
/// <param name="EntryId">Identifiant de l'entrée (pour ouvrir l'aperçu in-app).</param>
/// <param name="Kind">Type d'objet — libellé FR calculé côté front.</param>
/// <param name="Title">Titre affichable (métadonnée autorisée).</param>
/// <param name="DepartmentCode">Code Department propriétaire, ou null si non cloisonné.</param>
/// <param name="Confidentiality">Niveau de confidentialité (pour la pastille — double signal côté front).</param>
/// <param name="MissionRef">Référence de mission d'origine, si applicable.</param>
/// <param name="IsAuthoritative">Version faisant foi / report publié (US-080) — pilote le badge « Publié ».</param>
public sealed record SearchResultView(
    string EntryId,
    SearchKind Kind,
    string Title,
    string? DepartmentCode,
    ConfidentialityLevel Confidentiality,
    string? MissionRef,
    bool IsAuthoritative = false)
{
    /// <summary>Projette une entrée d'index AUTORISÉE (à n'appeler qu'après le filtre de droits).</summary>
    public static SearchResultView From(SearchIndexEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return new SearchResultView(
            entry.EntryId,
            entry.Kind,
            entry.Title,
            entry.OwnerDepartment?.Code,
            entry.Confidentiality,
            entry.MissionRef,
            entry.IsAuthoritative);
    }
}
