using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Knowledge.Domain;

/// <summary>
/// Value Object <c>PersonDescriptor</c> — description d'une personne présente à l'événement par
/// <c>catégorie / titre / organisation</c> UNIQUEMENT (US-071, SEC-REQ-14). Le modèle NE PRÉVOIT AUCUN
/// champ nominatif (nom/prénom) : la minimisation RGPD est STRUCTURELLE (abuse case : une saisie
/// nominative n'a aucun champ où atterrir et échoue à la validation).
/// </summary>
public sealed record PersonDescriptor
{
    public string Category { get; }
    public string Title { get; }
    public string Organisation { get; }

    private PersonDescriptor(string category, string title, string organisation)
    {
        Category = category;
        Title = title;
        Organisation = organisation;
    }

    /// <summary>
    /// Construit un descripteur non nominatif. Les trois champs structurés sont requis ; ABSENCE de champ
    /// nom/prénom par construction (minimisation RGPD, SEC-REQ-14). Une tentative d'insérer un nominatif
    /// (payload sans catégorie/titre/organisation valides) est rejetée ici.
    /// </summary>
    public static PersonDescriptor Of(string? category, string? title, string? organisation)
    {
        var c = KnowledgeText.SanitizeRequired(category, "person.category");
        var ti = KnowledgeText.SanitizeRequired(title, "person.title");
        var o = KnowledgeText.SanitizeRequired(organisation, "person.organisation");
        return new PersonDescriptor(c, ti, o);
    }
}

/// <summary>
/// Value Object des métadonnées non nominatives d'un <see cref="MissionReport"/> (US-071) : titre
/// d'événement, dates, lieu, pays, et personnes décrites par catégorie/titre/organisation (jamais de nominatif).
/// </summary>
public sealed record ReportMetadata
{
    public string EventTitle { get; }
    public DateTimeOffset StartDate { get; }
    public DateTimeOffset EndDate { get; }
    public string Location { get; }
    public string Country { get; }
    public IReadOnlyList<PersonDescriptor> People { get; }

    private ReportMetadata(
        string eventTitle, DateTimeOffset startDate, DateTimeOffset endDate,
        string location, string country, IReadOnlyList<PersonDescriptor> people)
    {
        EventTitle = eventTitle;
        StartDate = startDate;
        EndDate = endDate;
        Location = location;
        Country = country;
        People = people;
    }

    /// <summary>Valide et construit les métadonnées (dates cohérentes, champs requis, personnes non nominatives).</summary>
    public static ReportMetadata Of(
        string? eventTitle, DateTimeOffset startDate, DateTimeOffset endDate,
        string? location, string? country, IEnumerable<PersonDescriptor>? people)
    {
        var title = KnowledgeText.SanitizeRequired(eventTitle, "eventTitle");
        var loc = KnowledgeText.SanitizeRequired(location, "location");
        var ctry = KnowledgeText.SanitizeRequired(country, "country");

        if (startDate == default || endDate == default)
            throw new KnowledgeValidationException("dates", "Les dates d'événement sont requises et bien formées.");
        if (endDate < startDate)
            throw new KnowledgeValidationException("dates", "La date de fin ne peut précéder la date de début.");

        return new ReportMetadata(title, startDate, endDate, loc, ctry, (people ?? Enumerable.Empty<PersonDescriptor>()).ToList());
    }
}

/// <summary>
/// Aggregate Root <c>MissionReport</c> (domain-model.md §BC-06 ; US-071/072).
///
/// Rapport structuré et CONFORME (sans nominatif) d'une mission. Protège ses invariants :
///   - R-REP-01 : auto-créé en <c>Created(Unpublished)</c> à la création de la mission ; JAMAIS créé manuellement.
///   - R-REP-02 : visibilité org-wide SEULEMENT après <c>Published</c>.
///   - R-REP-03 : publication/dépublication réservées aux admins DataDoc (garde appliquée par le service).
///
/// Machine à états :
///   Created(Unpublished) --enrich--> Enriched(Unpublished) --publish(admin)--> Published --unpublish(admin)--> Unpublished
/// </summary>
public sealed class MissionReport
{
    public ReportId Id { get; }
    public MissionRef Mission { get; }

    /// <summary>Classification héritée (C0..C3) ; conditionne la cohérence de la diffusion org-wide (US-072).</summary>
    public ConfidentialityLevel Confidentiality { get; }

    public ReportLifecycleState Lifecycle { get; private set; }
    public PublicationStatus PublicationStatus { get; private set; }

    /// <summary>Métadonnées non nominatives (null tant que non enrichi — état Vide de US-071).</summary>
    public ReportMetadata? Metadata { get; private set; }

    public string? PublishedBy { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }

    private MissionReport(
        ReportId id, MissionRef mission, ConfidentialityLevel confidentiality,
        ReportLifecycleState lifecycle, PublicationStatus publicationStatus)
    {
        Id = id;
        Mission = mission;
        Confidentiality = confidentiality;
        Lifecycle = lifecycle;
        PublicationStatus = publicationStatus;
    }

    /// <summary>
    /// Auto-création à la création de la mission (R-REP-01). N'est JAMAIS appelée manuellement par un
    /// utilisateur : le service ne l'expose qu'en réaction à l'événement <c>MissionWorkspaceProvisioned</c>
    /// de BC-02 (intégration). État initial : Created(Unpublished).
    /// </summary>
    public static MissionReport AutoCreate(ReportId id, MissionRef mission, ConfidentialityLevel confidentiality)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(mission);
        return new MissionReport(id, mission, confidentiality, ReportLifecycleState.Created, PublicationStatus.Unpublished);
    }

    /// <summary>Reconstruction depuis un état déjà validé (persistance / clone copy-on-read).</summary>
    public static MissionReport Rehydrate(
        ReportId id, MissionRef mission, ConfidentialityLevel confidentiality,
        ReportLifecycleState lifecycle, PublicationStatus publicationStatus,
        ReportMetadata? metadata, string? publishedBy, DateTimeOffset? publishedAt)
        => new(id, mission, confidentiality, lifecycle, publicationStatus)
        {
            Metadata = metadata,
            PublishedBy = publishedBy,
            PublishedAt = publishedAt,
        };

    /// <summary>Le report n'a pas encore été enrichi (état Vide — US-071).</summary>
    public bool IsEmpty => Lifecycle == ReportLifecycleState.Created && Metadata is null;

    /// <summary>
    /// Enrichit le report avec ses métadonnées (US-071). Interdit tant que le report est <c>Published</c>
    /// (éditer exige de dépublier d'abord — cohérence de la diffusion). Fait passer en <c>Enriched</c> ;
    /// reste <c>Unpublished</c> (la publication est réservée aux admins, US-072).
    /// </summary>
    public void Enrich(ReportMetadata metadata)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        if (PublicationStatus == PublicationStatus.Published)
            throw new KnowledgeValidationException(
                "publicationStatus", "Un report publié doit être dépublié avant enrichissement (cohérence de diffusion).");

        Metadata = metadata;
        Lifecycle = ReportLifecycleState.Enriched;
    }

    /// <summary>
    /// Publie le report (R-REP-02/03). La garde de rôle (P07) est appliquée EN AMONT par le service.
    /// Ici on protège la machine à états : publication interdite si non enrichi ou déjà publié.
    /// </summary>
    public void Publish(string admin, DateTimeOffset at)
    {
        if (string.IsNullOrWhiteSpace(admin))
            throw new KnowledgeValidationException("admin", "L'acteur de publication est requis.");
        if (Lifecycle != ReportLifecycleState.Enriched)
            throw new KnowledgeValidationException("publish", "Un report non enrichi ne peut être publié.");
        if (PublicationStatus == PublicationStatus.Published)
            throw new KnowledgeValidationException("publish", "Le report est déjà publié.");

        PublicationStatus = PublicationStatus.Published;
        PublishedBy = admin.Trim();
        PublishedAt = at;
    }

    /// <summary>
    /// Dépublie le report (R-REP-02) — retrait immédiat de la visibilité org-wide. Réversible. La garde de
    /// rôle (P07) est appliquée EN AMONT par le service. Interdit si le report n'est pas publié.
    /// </summary>
    public void Unpublish()
    {
        if (PublicationStatus != PublicationStatus.Published)
            throw new KnowledgeValidationException("unpublish", "Le report n'est pas publié.");

        PublicationStatus = PublicationStatus.Unpublished;
        PublishedBy = null;
        PublishedAt = null;
    }
}
