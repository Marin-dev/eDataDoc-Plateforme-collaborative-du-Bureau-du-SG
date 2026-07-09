using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Documents.Domain;

/// <summary>
/// Entité <c>DocumentVersion</c> d'un <see cref="FinalDocument"/> (domain-model.md §BC-04, VO
/// <c>DocumentVersion</c>). Une version porte son origine, ses Contributions sources (si assemblée),
/// sa classification, et son état : courante (Source of Truth, R-FIN-01), figée (R-FIN-04), signée.
///
/// Les transitions sont pilotées par l'Aggregate Root <see cref="FinalDocument"/> (méthodes
/// <c>internal</c>) : une version n'est jamais mutée hors de son agrégat, ce qui garantit l'unicité de
/// la version faisant foi et l'immuabilité d'une version figée.
/// </summary>
public sealed class DocumentVersion
{
    private readonly List<ContributionRef> _sourceContributions;

    public DocumentVersionId Id { get; }

    /// <summary>Numéro de version croissant (1, 2, 3…) pour l'affichage et l'ordre (v1, v2…).</summary>
    public int Ordinal { get; }

    public DocumentOrigin Origin { get; }

    /// <summary>Contributions sources (identités seules) — non vide pour <see cref="DocumentOrigin.Assembled"/>.</summary>
    public IReadOnlyList<ContributionRef> SourceContributions => _sourceContributions;

    /// <summary>Référence du contenu produit (document assemblé ou fichier uploadé, stocké dans M365/SharePoint).</summary>
    public string ContentRef { get; private set; }

    /// <summary>
    /// Lien/chemin de fichier source OPTIONNEL (US-046 / DEC-0109) : chemin local en dev, URL SharePoint en
    /// prod. <b>Stocké tel quel</b> après validation du schéma par la couche application (liste blanche).
    /// <b>Suit la version</b> : une nouvelle version (US-054) porte son propre lien — cohérent avec
    /// l'immuabilité d'une version figée. Informatif : le MVP ne récupère ni ne rend le contenu pointé.
    /// Null = aucun lien.
    /// </summary>
    public string? SourceFileLink { get; }

    /// <summary>Classification héritée du contenu (la plus élevée des Contributions — C2/C3).</summary>
    public ConfidentialityLevel Classification { get; }

    /// <summary>Version faisant foi (R-FIN-01). Au plus une par <see cref="FinalDocument"/> à tout instant.</summary>
    public bool IsCurrentSourceOfTruth { get; private set; }

    /// <summary>Version figée (R-FIN-04) : soumise au sign-off, immuable. Toute édition crée une nouvelle version.</summary>
    public bool IsFrozen { get; private set; }

    /// <summary>Soumise au sign-off (BC-05) — déclenche le figement (US-044).</summary>
    public bool SubmittedForSignOff { get; private set; }

    /// <summary>Sign-off approuvé sur CETTE version exacte (retour BC-05). Requis pour le badge « Version faisant foi ».</summary>
    public bool IsSigned { get; private set; }

    /// <summary>Sign-off invalidé par la création d'une version plus récente (R-SGN-03).</summary>
    public bool SignOffInvalidated { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; }
    public DateTimeOffset? FrozenAtUtc { get; private set; }

    private DocumentVersion(
        DocumentVersionId id, int ordinal, DocumentOrigin origin, IEnumerable<ContributionRef> sources,
        string contentRef, ConfidentialityLevel classification, DateTimeOffset createdAtUtc,
        string? sourceFileLink)
    {
        Id = id;
        Ordinal = ordinal;
        Origin = origin;
        _sourceContributions = new List<ContributionRef>(sources ?? Enumerable.Empty<ContributionRef>());
        ContentRef = contentRef;
        Classification = classification;
        CreatedAtUtc = createdAtUtc;
        SourceFileLink = sourceFileLink;
    }

    // --- Fabrication : réservée à l'Aggregate Root. ---

    internal static DocumentVersion New(
        DocumentVersionId id, int ordinal, DocumentOrigin origin, IEnumerable<ContributionRef> sources,
        string contentRef, ConfidentialityLevel classification, DateTimeOffset createdAtUtc,
        string? sourceFileLink = null)
        => new(id, ordinal, origin, sources, contentRef, classification, createdAtUtc, sourceFileLink);

    /// <summary>Reconstruit une version depuis un état persisté (clone / historique).</summary>
    public static DocumentVersion Rehydrate(
        DocumentVersionId id, int ordinal, DocumentOrigin origin, IEnumerable<ContributionRef> sources,
        string contentRef, ConfidentialityLevel classification, DateTimeOffset createdAtUtc,
        bool isCurrentSourceOfTruth, bool isFrozen, bool submittedForSignOff, bool isSigned,
        bool signOffInvalidated, DateTimeOffset? frozenAtUtc, string? sourceFileLink = null)
    {
        var v = new DocumentVersion(id, ordinal, origin, sources, contentRef, classification, createdAtUtc, sourceFileLink)
        {
            IsCurrentSourceOfTruth = isCurrentSourceOfTruth,
            IsFrozen = isFrozen,
            SubmittedForSignOff = submittedForSignOff,
            IsSigned = isSigned,
            SignOffInvalidated = signOffInvalidated,
            FrozenAtUtc = frozenAtUtc
        };
        return v;
    }

    // --- Transitions (Aggregate Root uniquement). ---

    internal void MarkCurrent() => IsCurrentSourceOfTruth = true;
    internal void ClearCurrent() => IsCurrentSourceOfTruth = false;

    /// <summary>Fige la version (R-FIN-04). Idempotent : une version déjà figée reste figée.</summary>
    internal void Freeze(DateTimeOffset now)
    {
        if (!IsFrozen)
        {
            IsFrozen = true;
            FrozenAtUtc = now;
        }
        SubmittedForSignOff = true;
    }

    internal void MarkSigned() => IsSigned = true;
    internal void InvalidateSignOff() => SignOffInvalidated = true;

    /// <summary>
    /// Édition en place du contenu. Interdite si la version est figée (R-FIN-04, SEC-REQ-21) : le domaine
    /// refuse ; l'appelant doit créer une NOUVELLE version. Aucun acteur ne peut « défiger ».
    /// </summary>
    internal void EditContent(string newContentRef)
    {
        if (IsFrozen)
            throw new DocumentsValidationException("frozen",
                "Version figée (soumise au sign-off) : édition interdite. Créez une nouvelle version.");
        if (string.IsNullOrWhiteSpace(newContentRef))
            throw new DocumentsValidationException("content", "Le contenu de la version est requis.");
        ContentRef = newContentRef;
    }
}
