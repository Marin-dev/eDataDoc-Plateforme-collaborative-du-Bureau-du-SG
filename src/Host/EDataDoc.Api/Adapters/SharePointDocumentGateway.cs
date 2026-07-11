using System.Collections.Concurrent;

namespace EDataDoc.Api.Adapters;

// ================================================================================================
//  ADR-038 (POC) — Passerelle de fichiers SharePoint (capacité DÉDIÉE, infrastructure pure d'I/O).
//
//  Le host EXPOSE une capacité « collaborer sur des fichiers dans une bibliothèque SharePoint »
//  (lister / téléverser / télécharger). Ce n'est PAS un agrégat métier : aucune règle de domaine ici
//  (ADR-001 préservé) — seulement de l'I/O vers M365, découplé de BC-03/BC-04.
//
//  Deux implémentations (bascule par CONFIG dans Program.cs) :
//   - SimulatedSharePointDocumentGateway : bibliothèque EN MÉMOIRE (docs fictifs) → le POC tourne AVANT
//     que le tenant/app registration ne soit câblé.
//   - GraphSharePointDocumentGateway (fichier séparé) : app-only Graph REST via HttpClient (aucun package).
//
//  POC : données FICTIVES uniquement (posture DEC-0081). App-only (Sites.Selected) → pas d'ACL par
//  utilisateur SharePoint (limite assumée, cf. ADR-038 §Conséquences).
// ================================================================================================

/// <summary>Métadonnées d'un fichier de la bibliothèque SharePoint (jamais le binaire — voir Download).</summary>
public sealed record SharePointFileItem(
    string Id,
    string Name,
    long SizeBytes,
    string ContentType,
    string WebUrl,
    DateTimeOffset LastModifiedUtc);

/// <summary>Contenu binaire d'un fichier téléchargé.</summary>
public sealed record SharePointFileContent(byte[] Bytes, string ContentType, string FileName);

/// <summary>
/// Port host de la capacité fichiers SharePoint (ADR-038). Découplé des agrégats métier : c'est une
/// intégration d'infrastructure, exposée telle quelle par une surface HTTP dédiée (démo de collaboration).
/// </summary>
public interface ISharePointDocumentGateway
{
    /// <summary><c>false</c> = passerelle SIMULÉE (aucun tenant câblé) ; <c>true</c> = SharePoint réel.</summary>
    bool IsLive { get; }

    Task<IReadOnlyList<SharePointFileItem>> ListAsync(CancellationToken ct);

    Task<SharePointFileItem> UploadAsync(string fileName, string contentType, byte[] content, CancellationToken ct);

    /// <summary>Retourne le binaire, ou <c>null</c> si l'item est introuvable (404 neutre côté endpoint).</summary>
    Task<SharePointFileContent?> DownloadAsync(string itemId, CancellationToken ct);
}

/// <summary>
/// Passerelle SIMULÉE (ADR-038) : bibliothèque en mémoire, thread-safe, amorcée de docs FICTIFS. Permet de
/// démontrer le parcours (lister / téléverser / télécharger) sans tenant M365. Les <c>webUrl</c> sont des
/// URLs SharePoint plausibles mais INERTES (démonstration). AUCUNE donnée réelle.
/// </summary>
public sealed class SimulatedSharePointDocumentGateway : ISharePointDocumentGateway
{
    private readonly ConcurrentDictionary<string, StoredFile> _files = new(StringComparer.Ordinal);
    private int _counter;

    public SimulatedSharePointDocumentGateway()
    {
        // Amorce de démonstration (docs fictifs) — cohérente avec le seed de la mission MIS-DEMO-01.
        Seed("Note de cadrage — Sommet économique régional.docx",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            "Contenu fictif de démonstration — note de cadrage.");
        Seed("Briefing note — Secrétaire Général.pdf", "application/pdf",
            "Contenu fictif de démonstration — briefing note.");
        Seed("Fiche logistique — Conférence ministérielle.xlsx",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "Contenu fictif de démonstration — logistique.");
    }

    public bool IsLive => false;

    public Task<IReadOnlyList<SharePointFileItem>> ListAsync(CancellationToken ct)
    {
        IReadOnlyList<SharePointFileItem> items = _files.Values
            .OrderByDescending(f => f.Item.LastModifiedUtc)
            .Select(f => f.Item)
            .ToList();
        return Task.FromResult(items);
    }

    public Task<SharePointFileItem> UploadAsync(string fileName, string contentType, byte[] content, CancellationToken ct)
    {
        var id = $"SIM-{Interlocked.Increment(ref _counter):D4}";
        var item = new SharePointFileItem(
            id,
            fileName,
            content.LongLength,
            string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType,
            WebUrlFor(fileName),
            DateTimeOffset.UtcNow);
        _files[id] = new StoredFile(item, content);
        return Task.FromResult(item);
    }

    public Task<SharePointFileContent?> DownloadAsync(string itemId, CancellationToken ct)
    {
        if (_files.TryGetValue(itemId, out var stored))
            return Task.FromResult<SharePointFileContent?>(
                new SharePointFileContent(stored.Bytes, stored.Item.ContentType, stored.Item.Name));
        return Task.FromResult<SharePointFileContent?>(null);
    }

    private void Seed(string name, string contentType, string body)
    {
        var id = $"SIM-{Interlocked.Increment(ref _counter):D4}";
        var bytes = System.Text.Encoding.UTF8.GetBytes(body);
        _files[id] = new StoredFile(
            new SharePointFileItem(id, name, bytes.LongLength, contentType, WebUrlFor(name), DateTimeOffset.UtcNow),
            bytes);
    }

    private static string WebUrlFor(string fileName) =>
        // URL plausible mais inerte (démo) — le composant front SourceFileLink la classe « online » (https).
        $"https://contoso.sharepoint.com/sites/edatadoc-poc/Documents/{Uri.EscapeDataString(fileName)}";

    private sealed record StoredFile(SharePointFileItem Item, byte[] Bytes);
}
