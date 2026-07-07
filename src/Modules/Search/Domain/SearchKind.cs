namespace EDataDoc.Modules.Search.Domain;

/// <summary>
/// Nature d'une entrée de recherche (domain-model.md §BC-07 `SearchIndexEntry.kind`).
/// La recherche légère couvre quatre types d'objets réutilisables à travers les missions et le
/// Knowledge Centre. Le libellé FR affiché est calculé côté front (searchLabels), jamais ici.
/// </summary>
public enum SearchKind
{
    /// <summary>Mission / MissionWorkspace (BC-02).</summary>
    Mission,

    /// <summary>Document final ou input (BC-04 / BC-06).</summary>
    Document,

    /// <summary>Personne (annuaire non nominatif sensible — cf. question ouverte écran 12).</summary>
    Person,

    /// <summary>Élément curé du Knowledge Centre : mission report publié, référence, template (BC-06).</summary>
    KnowledgeItem
}
