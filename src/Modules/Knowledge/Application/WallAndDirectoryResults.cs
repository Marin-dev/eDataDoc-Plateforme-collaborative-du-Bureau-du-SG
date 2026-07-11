using Edatadoc.Access.Domain;
using EDataDoc.Modules.Knowledge.Domain;

namespace EDataDoc.Modules.Knowledge.Application;

// ================================================================================================
//  O4 — Vues de lecture (DTO) + commandes du DataDoc Wall et des Annuaires (Contacts / Hôtels).
//  Valeurs canoniques (enum/EN) ; les libellés FR sont portés par l'UI (DEC-0021 / R4). Les vues ne
//  matérialisent QUE des éléments habilités (filtre serveur R-ACC-04 appliqué en amont).
// ================================================================================================

/// <summary>Vue d'une annonce du DataDoc Wall (O4). Corps inerte ; horodatage serveur.</summary>
public sealed record WallPostView(
    string PostId,
    string Title,
    string Body,
    WallPostCategory Category,
    string PublishedBy,
    DateTimeOffset PublishedAt,
    ConfidentialityLevel Confidentiality,
    string? Department,
    string? RelatedMissionId);

/// <summary>
/// Vue du fil du DataDoc Wall (O4) : annonces habilitées en ordre ANTÉ-CHRONOLOGIQUE. L'état Vide
/// (<see cref="IsEmpty"/>) déclenche une sortie côté UI (pas d'impasse).
/// </summary>
public sealed record WallView(IReadOnlyList<WallPostView> Posts)
{
    public bool IsEmpty => Posts.Count == 0;
}

/// <summary>Vue d'une entrée d'annuaire (O4) : champs communs + spécifiques par type (Contact / Hôtel).</summary>
public sealed record DirectoryEntryView(
    string EntryId,
    DirectoryEntryKind Kind,
    string Name,
    string? Role,
    string? Organization,
    string? Email,
    string? Phone,
    string? City,
    string? ContactPhone,
    string? Notes,
    string? Country,
    ConfidentialityLevel Confidentiality,
    string? Department,
    IReadOnlyList<string> Tags);

/// <summary>
/// Vue d'un répertoire (O4) : entrées habilitées d'un type donné (Contacts OU Hôtels), après filtre léger.
/// L'état Vide déclenche une sortie côté UI (bascule d'annuaire / retrait des filtres).
/// </summary>
public sealed record DirectoryView(DirectoryEntryKind Kind, IReadOnlyList<DirectoryEntryView> Entries)
{
    public bool IsEmpty => Entries.Count == 0;
}

/// <summary>Commande de publication d'une annonce du DataDoc Wall (O4). Réservée P03/P07 (garde SERVEUR).</summary>
public sealed record PublishWallPostCommand
{
    public required string Title { get; init; }
    public required string Body { get; init; }
    /// <summary>Catégorie optionnelle (défaut : Announcement).</summary>
    public WallPostCategory Category { get; init; } = WallPostCategory.Announcement;
    public ConfidentialityLevel Confidentiality { get; init; } = ConfidentialityLevel.PublicInternal;
    /// <summary>Cloisonnement optionnel par Department (null = annonce transverse).</summary>
    public string? DepartmentCode { get; init; }
    public string? RelatedMissionId { get; init; }
}

/// <summary>Requête de consultation d'un répertoire (O4) : type + filtre léger optionnel (non-IA, côté données autorisées).</summary>
public sealed record DirectoryQuery
{
    public required DirectoryEntryKind Kind { get; init; }
    /// <summary>Terme de filtre léger optionnel (nom / organisation / ville / pays). Appliqué côté données AUTORISÉES.</summary>
    public string? Filter { get; init; }
}

/// <summary>Commande de gestion (ajout / mise à jour) d'une entrée d'annuaire (O4). Réservée P05/P07 (garde SERVEUR).</summary>
public sealed record UpsertDirectoryEntryCommand
{
    /// <summary>Identité de l'entrée à mettre à jour ; null/vide = création (identité attribuée serveur).</summary>
    public string? EntryId { get; init; }
    public required DirectoryEntryKind Kind { get; init; }
    public required string Name { get; init; }

    // Contact
    public string? Role { get; init; }
    public string? Organization { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }

    // Hotel
    public string? City { get; init; }
    public string? ContactPhone { get; init; }
    public string? Notes { get; init; }

    // Commun
    public string? Country { get; init; }
    public ConfidentialityLevel Confidentiality { get; init; } = ConfidentialityLevel.PublicInternal;
    public string? DepartmentCode { get; init; }
    public IReadOnlyList<string>? Tags { get; init; }
}
