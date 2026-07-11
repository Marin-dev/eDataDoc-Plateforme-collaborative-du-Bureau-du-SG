using System.Net.Http.Headers;
using System.Text.Json;
using EDataDoc.Api.Options;
using Microsoft.Extensions.Options;

namespace EDataDoc.Api.Adapters;

// ================================================================================================
//  ADR-038 (POC) — Passerelle SharePoint RÉELLE : Microsoft Graph app-only, via HttpClient (framework),
//  SANS aucun package (ni Microsoft.Graph ni Azure.Identity — doctrine « no new packages », DEC-0096).
//
//  Auth : flux CLIENT CREDENTIALS (app-only, Sites.Selected) — POST {authority}/{tenant}/oauth2/v2.0/token,
//  scope https://graph.microsoft.com/.default. Le token est mis en cache jusqu'à ~1 min avant expiration.
//  Le secret d'app vient de M365GraphOptions (Key Vault / secret.txt local) — jamais committé (ADR-038).
//
//  Résidence : toutes les opérations restent dans le site SharePoint ciblé (Sites.Selected, moindre
//  privilège). Aucune donnée réelle au POC (posture DEC-0081) — bibliothèque de TEST, contenu fictif.
// ================================================================================================

public sealed class GraphSharePointDocumentGateway : ISharePointDocumentGateway
{
    private readonly HttpClient _http;
    private readonly M365GraphOptions _options;
    private readonly SemaphoreSlim _tokenLock = new(1, 1);
    private string? _cachedToken;
    private DateTimeOffset _tokenExpiresAt = DateTimeOffset.MinValue;

    public GraphSharePointDocumentGateway(HttpClient http, IOptions<M365GraphOptions> options)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _options = (options ?? throw new ArgumentNullException(nameof(options))).Value;
    }

    public bool IsLive => true;

    private string SiteId => _options.SitesSelectedScopeId!;
    private string GraphBase => _options.GraphBaseUrl.TrimEnd('/');

    public async Task<IReadOnlyList<SharePointFileItem>> ListAsync(CancellationToken ct)
    {
        using var req = await AuthorizedRequestAsync(HttpMethod.Get, $"{GraphBase}/sites/{SiteId}/drive/root/children", ct);
        using var res = await _http.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();
        await using var stream = await res.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        var items = new List<SharePointFileItem>();
        if (doc.RootElement.TryGetProperty("value", out var value) && value.ValueKind == JsonValueKind.Array)
            foreach (var el in value.EnumerateArray())
                if (el.TryGetProperty("file", out _)) // ignore les dossiers : seulement des fichiers
                    items.Add(MapDriveItem(el));
        return items;
    }

    public async Task<SharePointFileItem> UploadAsync(string fileName, string contentType, byte[] content, CancellationToken ct)
    {
        // Upload simple (fichiers < 4 Mo, suffisant pour un POC) : PUT .../root:/{name}:/content.
        var encodedName = Uri.EscapeDataString(fileName);
        using var req = await AuthorizedRequestAsync(
            HttpMethod.Put, $"{GraphBase}/sites/{SiteId}/drive/root:/{encodedName}:/content", ct);
        var body = new ByteArrayContent(content);
        body.Headers.ContentType = new MediaTypeHeaderValue(
            string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType);
        req.Content = body;

        using var res = await _http.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();
        await using var stream = await res.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        return MapDriveItem(doc.RootElement);
    }

    public async Task<SharePointFileContent?> DownloadAsync(string itemId, CancellationToken ct)
    {
        var encodedId = Uri.EscapeDataString(itemId);
        using var req = await AuthorizedRequestAsync(
            HttpMethod.Get, $"{GraphBase}/sites/{SiteId}/drive/items/{encodedId}/content", ct);
        using var res = await _http.SendAsync(req, ct);
        if (res.StatusCode == System.Net.HttpStatusCode.NotFound)
            return null;
        res.EnsureSuccessStatusCode();

        var bytes = await res.Content.ReadAsByteArrayAsync(ct);
        var contentType = res.Content.Headers.ContentType?.ToString() ?? "application/octet-stream";
        var fileName = res.Content.Headers.ContentDisposition?.FileNameStar
            ?? res.Content.Headers.ContentDisposition?.FileName?.Trim('"')
            ?? itemId;
        return new SharePointFileContent(bytes, contentType, fileName);
    }

    private static SharePointFileItem MapDriveItem(JsonElement el)
    {
        var id = el.GetProperty("id").GetString() ?? string.Empty;
        var name = el.TryGetProperty("name", out var n) ? n.GetString() ?? id : id;
        var size = el.TryGetProperty("size", out var s) && s.TryGetInt64(out var sv) ? sv : 0L;
        var webUrl = el.TryGetProperty("webUrl", out var w) ? w.GetString() ?? string.Empty : string.Empty;
        var contentType = el.TryGetProperty("file", out var file)
            && file.TryGetProperty("mimeType", out var mt)
            ? mt.GetString() ?? "application/octet-stream"
            : "application/octet-stream";
        var modified = el.TryGetProperty("lastModifiedDateTime", out var lm) && lm.TryGetDateTimeOffset(out var dt)
            ? dt
            : DateTimeOffset.UtcNow;
        return new SharePointFileItem(id, name, size, contentType, webUrl, modified);
    }

    private async Task<HttpRequestMessage> AuthorizedRequestAsync(HttpMethod method, string url, CancellationToken ct)
    {
        var token = await GetTokenAsync(ct);
        var req = new HttpRequestMessage(method, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return req;
    }

    private async Task<string> GetTokenAsync(CancellationToken ct)
    {
        if (_cachedToken is not null && DateTimeOffset.UtcNow < _tokenExpiresAt)
            return _cachedToken;

        await _tokenLock.WaitAsync(ct);
        try
        {
            if (_cachedToken is not null && DateTimeOffset.UtcNow < _tokenExpiresAt)
                return _cachedToken;

            var tokenUrl = $"{_options.AuthorityBaseUrl.TrimEnd('/')}/{_options.TenantId}/oauth2/v2.0/token";
            using var form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = _options.ClientId!,
                ["client_secret"] = _options.ClientSecret!,
                ["scope"] = "https://graph.microsoft.com/.default",
                ["grant_type"] = "client_credentials",
            });
            using var res = await _http.PostAsync(tokenUrl, form, ct);
            res.EnsureSuccessStatusCode();
            await using var stream = await res.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

            var token = doc.RootElement.GetProperty("access_token").GetString()
                ?? throw new InvalidOperationException("Réponse de token Graph sans access_token.");
            var expiresIn = doc.RootElement.TryGetProperty("expires_in", out var ei) && ei.TryGetInt32(out var secs)
                ? secs
                : 3600;
            _cachedToken = token;
            _tokenExpiresAt = DateTimeOffset.UtcNow.AddSeconds(Math.Max(60, expiresIn - 60));
            return token;
        }
        finally
        {
            _tokenLock.Release();
        }
    }
}
