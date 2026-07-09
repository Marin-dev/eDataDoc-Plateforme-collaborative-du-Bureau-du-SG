using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Knowledge.Domain;

// ================================================================================================
//  O4 — DataDoc Wall + Annuaires (Contacts / Hôtels). Read models curés du Knowledge Centre (BC-06),
//  complémentaires de la mémoire DOCUMENTAIRE (US-081). Spec : 02-ui/ecrans/knowledge-centre-datadoc-wall.md.
//
//  Ces read models portent la classification + le cloisonnement Department nécessaires au filtre par droits
//  (R-ACC-04 / R-SRC-02) appliqué CÔTÉ SERVEUR (jamais post-filtrage client). Les champs de texte libre
//  (corps d'annonce, notes d'annuaire) sont NEUTRALISÉS et BORNÉS à la frontière du domaine (SEC-REQ-19,
//  défense en profondeur) ; l'échappement anti-injection final reste au sink de rendu (ADR-013).
// ================================================================================================

/// <summary>Catégorie d'une annonce du DataDoc Wall (O4). Ensemble FERMÉ ; le libellé FR est porté par l'UI (DEC-0021).</summary>
public enum WallPostCategory
{
    /// <summary>Annonce (Announcement).</summary>
    Announcement,
    /// <summary>Rappel (Reminder).</summary>
    Reminder,
    /// <summary>Information organisationnelle (Information).</summary>
    Information
}

/// <summary>Type d'une entrée d'annuaire (O4) : interlocuteur (Contact) ou hébergement de référence (Hotel).</summary>
public enum DirectoryEntryKind
{
    /// <summary>Contact — interlocuteur interne/externe du Bureau.</summary>
    Contact,
    /// <summary>Hôtel — hébergement de référence pour la logistique de mission.</summary>
    Hotel
}

/// <summary>Identité d'une annonce du DataDoc Wall (read model O4).</summary>
public sealed record WallPostId
{
    public string Value { get; }
    private WallPostId(string value) => Value = value;

    public static WallPostId Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new KnowledgeValidationException("WallPostId", "WallPostId requis.");
        return new WallPostId(value.Trim());
    }

    public override string ToString() => Value;
}

/// <summary>Identité d'une entrée d'annuaire (read model O4).</summary>
public sealed record DirectoryEntryId
{
    public string Value { get; }
    private DirectoryEntryId(string value) => Value = value;

    public static DirectoryEntryId Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new KnowledgeValidationException("DirectoryEntryId", "DirectoryEntryId requis.");
        return new DirectoryEntryId(value.Trim());
    }

    public override string ToString() => Value;
}

/// <summary>
/// Read model <c>DataDocWallPost</c> (O4) — une annonce du mur d'actualités du Bureau du SG. Créé par une
/// publication réservée (P03/P07, garde SERVEUR) ; l'horodatage de publication est SERVEUR (SEC-REQ-17).
/// Corps INERTE (anti-XSS au sink) ; cloisonnement optionnel par Department (R-ACC-04).
/// </summary>
public sealed class DataDocWallPost
{
    public WallPostId Id { get; }
    public string Title { get; }
    /// <summary>Corps court, NEUTRALISÉ/borné au domaine (inerte à l'affichage — anti-XSS au sink).</summary>
    public string Body { get; }
    public WallPostCategory Category { get; }
    /// <summary>Auteur nominatif habilité (ProfileId serveur).</summary>
    public string PublishedBy { get; }
    /// <summary>Horodatage SERVEUR de la publication (SEC-REQ-17).</summary>
    public DateTimeOffset PublishedAt { get; }
    public ConfidentialityLevel Confidentiality { get; }
    /// <summary>Cloisonnement optionnel par Department (null = annonce transverse org-wide). Sert le filtre R-SRC-02.</summary>
    public Department? Department { get; }
    /// <summary>Lien optionnel vers une mission (traçabilité présentationnelle ; référence par identité seule).</summary>
    public string? RelatedMissionId { get; }

    private DataDocWallPost(
        WallPostId id, string title, string body, WallPostCategory category, string publishedBy,
        DateTimeOffset publishedAt, ConfidentialityLevel confidentiality, Department? department, string? relatedMissionId)
    {
        Id = id;
        Title = title;
        Body = body;
        Category = category;
        PublishedBy = publishedBy;
        PublishedAt = publishedAt;
        Confidentiality = confidentiality;
        Department = department;
        RelatedMissionId = relatedMissionId;
    }

    /// <summary>Publie une annonce (O4). Sanitize/borne le titre (obligatoire) et le corps (obligatoire, court).</summary>
    public static DataDocWallPost Publish(
        WallPostId id, string? title, string? body, WallPostCategory category, string publishedBy,
        DateTimeOffset publishedAt, ConfidentialityLevel confidentiality,
        Department? department = null, string? relatedMissionId = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (string.IsNullOrWhiteSpace(publishedBy))
            throw new KnowledgeValidationException("publishedBy", "Auteur requis.");
        var cleanTitle = KnowledgeText.SanitizeRequired(title, "title");
        var cleanBody = KnowledgeText.SanitizeRequired(body, "body", KnowledgeText.MaxDescriptionLength);
        var cleanMission = KnowledgeText.SanitizeOptional(relatedMissionId, "relatedMissionId");
        return new DataDocWallPost(id, cleanTitle, cleanBody, category, publishedBy.Trim(), publishedAt,
            confidentiality, department, cleanMission);
    }

    /// <summary>Reconstruction depuis un état déjà validé (persistance / clone copy-on-read).</summary>
    public static DataDocWallPost Rehydrate(
        WallPostId id, string title, string body, WallPostCategory category, string publishedBy,
        DateTimeOffset publishedAt, ConfidentialityLevel confidentiality, Department? department, string? relatedMissionId)
        => new(id, title, body, category, publishedBy, publishedAt, confidentiality, department, relatedMissionId);
}

/// <summary>
/// Read model <c>DirectoryEntry</c> (O4) — une entrée d'annuaire, Contact OU Hôtel (discriminée par
/// <see cref="Kind"/>). Champs communs (nom, confidentialité, cloisonnement, tags) + champs spécifiques par
/// type. Notes/champs libres NEUTRALISÉS/bornés au domaine (inerte à l'affichage). Gestion réservée P05/P07
/// (garde SERVEUR) ; cloisonnement R-ACC-04 (données personnelles des Contacts — RGPD).
/// </summary>
public sealed class DirectoryEntry
{
    public DirectoryEntryId Id { get; }
    public DirectoryEntryKind Kind { get; }
    public string Name { get; }

    // ---- Contact ----
    /// <summary>Fonction / rôle (Contact).</summary>
    public string? Role { get; }
    public string? Organization { get; }
    public string? Email { get; }
    public string? Phone { get; }

    // ---- Hotel ----
    public string? City { get; }
    public string? ContactPhone { get; }
    /// <summary>Notes (tarif négocié, référence — Hotel), inerte au domaine.</summary>
    public string? Notes { get; }

    // ---- Commun ----
    /// <summary>Pays (Contact et Hotel).</summary>
    public string? Country { get; }
    public ConfidentialityLevel Confidentiality { get; }
    /// <summary>Cloisonnement optionnel par Department (null = transverse). Sert le filtre R-SRC-02.</summary>
    public Department? Department { get; }
    public IReadOnlyList<string> Tags { get; }

    private DirectoryEntry(
        DirectoryEntryId id, DirectoryEntryKind kind, string name, string? role, string? organization,
        string? email, string? phone, string? city, string? contactPhone, string? notes, string? country,
        ConfidentialityLevel confidentiality, Department? department, IReadOnlyList<string> tags)
    {
        Id = id;
        Kind = kind;
        Name = name;
        Role = role;
        Organization = organization;
        Email = email;
        Phone = phone;
        City = city;
        ContactPhone = contactPhone;
        Notes = notes;
        Country = country;
        Confidentiality = confidentiality;
        Department = department;
        Tags = tags;
    }

    /// <summary>Crée/valide une entrée Contact (O4). Sanitize les champs texte ; borne les tags.</summary>
    public static DirectoryEntry CreateContact(
        DirectoryEntryId id, string? name, string? role, string? organization, string? email, string? phone,
        string? country, ConfidentialityLevel confidentiality, Department? department = null, IEnumerable<string>? tags = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        return new DirectoryEntry(
            id, DirectoryEntryKind.Contact,
            KnowledgeText.SanitizeRequired(name, "name"),
            KnowledgeText.SanitizeOptional(role, "role"),
            KnowledgeText.SanitizeOptional(organization, "organization"),
            KnowledgeText.SanitizeOptional(email, "email"),
            KnowledgeText.SanitizeOptional(phone, "phone"),
            city: null, contactPhone: null, notes: null,
            KnowledgeText.SanitizeOptional(country, "country"),
            confidentiality, department, SanitizeTags(tags));
    }

    /// <summary>Crée/valide une entrée Hôtel (O4). Sanitize les champs texte ; borne les tags.</summary>
    public static DirectoryEntry CreateHotel(
        DirectoryEntryId id, string? name, string? city, string? country, string? contactPhone, string? notes,
        ConfidentialityLevel confidentiality, Department? department = null, IEnumerable<string>? tags = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        return new DirectoryEntry(
            id, DirectoryEntryKind.Hotel,
            KnowledgeText.SanitizeRequired(name, "name"),
            role: null, organization: null, email: null, phone: null,
            KnowledgeText.SanitizeOptional(city, "city"),
            KnowledgeText.SanitizeOptional(contactPhone, "contactPhone"),
            KnowledgeText.SanitizeOptional(notes, "notes", KnowledgeText.MaxDescriptionLength),
            KnowledgeText.SanitizeOptional(country, "country"),
            confidentiality, department, SanitizeTags(tags));
    }

    /// <summary>Reconstruction depuis un état déjà validé (persistance / clone copy-on-read).</summary>
    public static DirectoryEntry Rehydrate(
        DirectoryEntryId id, DirectoryEntryKind kind, string name, string? role, string? organization,
        string? email, string? phone, string? city, string? contactPhone, string? notes, string? country,
        ConfidentialityLevel confidentiality, Department? department, IReadOnlyList<string> tags)
        => new(id, kind, name, role, organization, email, phone, city, contactPhone, notes, country,
            confidentiality, department, tags);

    private static IReadOnlyList<string> SanitizeTags(IEnumerable<string>? tags)
    {
        if (tags is null)
            return Array.Empty<string>();
        // Borne : 10 tags max, chacun sanitisé/borné ; les vides sont ignorés.
        return tags
            .Select(t => KnowledgeText.SanitizeOptional(t, "tag", 60))
            .Where(t => t is not null)
            .Select(t => t!)
            .Take(10)
            .ToList();
    }
}
