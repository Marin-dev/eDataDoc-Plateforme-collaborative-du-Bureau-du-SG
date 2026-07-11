using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.Requests.Domain;

namespace EDataDoc.Modules.Requests.Infrastructure;

/// <summary>Levée quand le référentiel BC-03 est indisponible (simule l'état Erreur — US-030..036/US-002).</summary>
public sealed class RequestsStoreUnavailableException : Exception
{
    public RequestsStoreUnavailableException() : base("Référentiel des demandes indisponible.") { }
}

/// <summary>
/// Adaptateur en mémoire du référentiel <see cref="InputRequest"/> (MVP / support de test).
///
/// Sémantique COPY-ON-READ : <see cref="TryGet"/>/<see cref="All"/> renvoient des CLONES de l'état
/// committé, et <see cref="Save"/> remplace le snapshot committé. Conséquence : si <see cref="Save"/>
/// échoue (indisponible), l'état committé reste INCHANGÉ (la saisie n'est pas perdue). Aucune API de
/// SUPPRESSION physique n'est exposée (R-INP-03 : seule l'annulation tracée existe — US-035).
///
/// L'adaptateur EF Core (schéma <c>requests</c>) le remplacera sans toucher au domaine.
/// </summary>
public sealed class InMemoryInputRequestStore : IInputRequestStore
{
    private readonly Dictionary<string, InputRequest> _committed = new(StringComparer.Ordinal);

    /// <summary>Interrupteur de test : force l'indisponibilité à l'ÉCRITURE.</summary>
    public bool SimulateUnavailable { get; set; }

    /// <summary>Interrupteur de test : force l'indisponibilité à la LECTURE.</summary>
    public bool SimulateReadUnavailable { get; set; }

    public void Save(InputRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (SimulateUnavailable)
            throw new RequestsStoreUnavailableException();
        _committed[request.Id.Value] = Clone(request);
    }

    public bool TryGet(RequestId id, out InputRequest request)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (SimulateReadUnavailable)
            throw new RequestsStoreUnavailableException();
        if (_committed.TryGetValue(id.Value, out var committed))
        {
            request = Clone(committed);
            return true;
        }
        request = null!;
        return false;
    }

    public IReadOnlyList<InputRequest> All()
    {
        if (SimulateReadUnavailable)
            throw new RequestsStoreUnavailableException();
        return _committed.Values.Select(Clone).ToList();
    }

    /// <summary>Nombre de demandes committées (support de test : vérifier l'absence de suppression physique).</summary>
    public int Count => _committed.Count;

    private static InputRequest Clone(InputRequest source) =>
        InputRequest.Rehydrate(
            source.Id, source.Mission, source.MeetingRef, source.Title, source.Deliverables, source.Topic,
            source.Audience, source.TypeOfSpeech, source.Length, source.Comments, source.SendBy,
            source.Classification,
            source.Drafts.Select(d => DraftDocument.Rehydrate(
                d.Id, d.Department, d.Deliverable, d.Status,
                d.ProposedTopics, d.RevisionHistory, d.WorkingContent)));
}

/// <summary>
/// Adaptateur en mémoire des brouillons de demande NON émis (US-030, R-AUDIT-09). Copy-on-read implicite
/// (record immuable). Aucune suppression physique exposée. L'adaptateur EF Core le remplacera à terme.
/// </summary>
public sealed class InMemoryInputRequestDraftStore : IInputRequestDraftStore
{
    private readonly Dictionary<string, SavedInputRequestDraft> _committed = new(StringComparer.Ordinal);

    /// <summary>Interrupteur de test : force l'indisponibilité à l'ÉCRITURE.</summary>
    public bool SimulateUnavailable { get; set; }

    public void Save(SavedInputRequestDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        if (SimulateUnavailable)
            throw new RequestsStoreUnavailableException();
        _committed[draft.DraftRef] = draft;
    }

    public IReadOnlyList<SavedInputRequestDraft> All() => _committed.Values.ToList();

    public int Count => _committed.Count;
}

/// <summary>
/// Adaptateur en mémoire des <see cref="Contribution"/> (MVP / support de test). Conserve l'HISTORIQUE
/// des soumissions par Draft (R-INP-05 : pas d'écrasement silencieux). Copy-on-read.
/// </summary>
public sealed class InMemoryContributionStore : IContributionStore
{
    private readonly Dictionary<string, Contribution> _committed = new(StringComparer.Ordinal);

    public void Save(Contribution contribution)
    {
        ArgumentNullException.ThrowIfNull(contribution);
        _committed[contribution.Id.Value] = Clone(contribution);
    }

    public IReadOnlyList<Contribution> ForDraft(DraftId draftId)
    {
        ArgumentNullException.ThrowIfNull(draftId);
        return _committed.Values
            .Where(c => c.DraftId == draftId)
            .Select(Clone)
            .OrderBy(c => c.SubmittedAtUtc)
            .ToList();
    }

    public IReadOnlyList<Contribution> All() => _committed.Values.Select(Clone).ToList();

    private static Contribution Clone(Contribution source) =>
        Contribution.Rehydrate(
            source.Id, source.DraftId, source.RequestId, source.Department, source.SubmittedContentRef,
            source.Classification, source.SubmittedAtUtc, source.SelectableForAssembly,
            // ADR-039 : AttachmentRef est un record — la copie préserve HasStoredContent (marqueur de contenu stocké).
            source.Attachments,
            // US-046 : préserver le lien/chemin fichier à travers la copie (copy-on-read).
            source.SourceFileLink,
            // US-039 : préserver le verdict de révision + traçabilité de validation à travers la copie.
            source.ReviewStatus, source.ValidatedByProfileId, source.ValidatedAtUtc);
}

/// <summary>
/// Adaptateur EN MÉMOIRE du content store des pièces jointes (ADR-039, POC NonProduction). Conserve les
/// OCTETS réels indexés par la référence interne <c>ContentRef</c ; thread-safe (concurrence des requêtes
/// HTTP). Le contenu ne survit PAS au redémarrage (limite POC assumée). Substituable par un adaptateur
/// durable (EF Core / SharePoint) sans toucher au domaine. En Production, le module utilise à la place
/// <see cref="NullAttachmentContentStore"/> (fail-closed, aucun octet — DEC-0077).
/// </summary>
public sealed class InMemoryAttachmentContentStore : IAttachmentContentStore
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, StoredAttachmentContent> _content
        = new(StringComparer.Ordinal);

    public void Put(string contentRef, byte[] bytes, string contentType)
    {
        if (string.IsNullOrWhiteSpace(contentRef) || bytes is null)
            return;
        _content[contentRef] = new StoredAttachmentContent(
            bytes, string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType, contentRef);
    }

    public bool TryGet(string contentRef, out StoredAttachmentContent content)
    {
        if (!string.IsNullOrWhiteSpace(contentRef) && _content.TryGetValue(contentRef, out var stored))
        {
            content = stored;
            return true;
        }
        content = null!;
        return false;
    }

    /// <summary>Nombre d'entrées stockées (support de test : prouver l'aller-retour stockage→lecture).</summary>
    public int Count => _content.Count;
}

/// <summary>Fournisseur d'identités déterministe (préfixe + compteur) — reproductible pour les tests.</summary>
public sealed class SequentialRequestIdFactory : IRequestIdFactory
{
    private int _requestCounter;
    private int _draftCounter;
    private int _contributionCounter;

    public string NewRequestId() => $"REQ-{++_requestCounter:D4}";
    public string NewDraftId() => $"DRF-{++_draftCounter:D4}";
    public string NewContributionId() => $"CON-{++_contributionCounter:D4}";
}

/// <summary>
/// Scanner antimalware « propre par défaut » pour le MVP / support de test (SEC-REQ-20). Il applique un
/// contrôle de CONFORMITÉ minimal (extension Office autorisée, taille bornée) mais NE remplace PAS
/// l'analyse antimalware réelle, fournie par l'adaptateur d'intégration (@devops / @security).
/// </summary>
public sealed class ConformanceAttachmentScanner : IAttachmentScanner
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".docx", ".doc", ".pptx", ".ppt", ".xlsx", ".xls", ".pdf"
    };

    private readonly long _maxSizeBytes;

    public ConformanceAttachmentScanner(long maxSizeBytes = 25L * 1024 * 1024) => _maxSizeBytes = maxSizeBytes;

    public AttachmentScanResult Scan(IncomingAttachment attachment)
    {
        ArgumentNullException.ThrowIfNull(attachment);
        var ext = System.IO.Path.GetExtension(attachment.Filename);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
            return AttachmentScanResult.Rejected($"Extension non autorisée: {ext}");
        if (attachment.SizeBytes <= 0 || attachment.SizeBytes > _maxSizeBytes)
            return AttachmentScanResult.Rejected("Taille de fichier hors limite.");
        return AttachmentScanResult.Clean();
    }
}
