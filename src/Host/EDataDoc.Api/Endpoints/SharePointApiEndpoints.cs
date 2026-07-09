using EDataDoc.Api.Adapters;

namespace EDataDoc.Api.Endpoints;

// ================================================================================================
//  ADR-038 (POC) — Surface HTTP de la capacité « Fichiers SharePoint » (démo de collaboration).
//
//  EXPOSE la passerelle ISharePointDocumentGateway (simulée OU Graph app-only selon la config) au front.
//  Aucune logique métier (ADR-001) : lister / téléverser / télécharger, délégués à la passerelle.
//  Bornée NonProduction (mappée dans le bloc registerSimulatedLogin de Program.cs) ; données FICTIVES.
//
//  Autorisation : le middleware SimulatedProfileValidationMiddleware refuse en amont tout cookie de profil
//  explicitement invalide (US-001 AC3). Le cloisonnement FIN par utilisateur SharePoint est HORS POC
//  (app-only, Sites.Selected — cf. ADR-038 §Conséquences).
// ================================================================================================

/// <summary>Mappe la surface HTTP de la capacité fichiers SharePoint (POC, ADR-038).</summary>
public static class SharePointApiEndpoints
{
    private const long MaxUploadBytes = 4L * 1024 * 1024; // upload simple Graph (< 4 Mo) — suffisant pour un POC.

    public static IEndpointRouteBuilder MapSharePointApi(this IEndpointRouteBuilder app)
    {
        var v1 = app.MapGroup("/api/v1/sharepoint");

        // Lister les fichiers de la bibliothèque de démonstration. `live` = true si SharePoint réel câblé.
        v1.MapGet("/files", async (ISharePointDocumentGateway gateway, CancellationToken ct) =>
        {
            var files = await gateway.ListAsync(ct);
            return Results.Ok(new { live = gateway.IsLive, files });
        });

        // Téléverser un fichier (multipart/form-data, champ « file »).
        v1.MapPost("/files", async (HttpContext ctx, ISharePointDocumentGateway gateway, CancellationToken ct) =>
        {
            if (!ctx.Request.HasFormContentType)
                return Results.BadRequest(new { message = "multipart/form-data attendu (champ « file »)." });

            var form = await ctx.Request.ReadFormAsync(ct);
            var file = form.Files["file"];
            if (file is null || file.Length == 0)
                return Results.BadRequest(new { message = "Aucun fichier fourni." });
            if (file.Length > MaxUploadBytes)
                return Results.BadRequest(new { message = "Fichier trop volumineux pour le POC (max 4 Mo)." });

            await using var stream = file.OpenReadStream();
            using var buffer = new MemoryStream();
            await stream.CopyToAsync(buffer, ct);

            var item = await gateway.UploadAsync(
                file.FileName,
                string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
                buffer.ToArray(),
                ct);
            return Results.Ok(item);
        }).DisableAntiforgery();

        // Télécharger le binaire d'un fichier (404 neutre si introuvable).
        v1.MapGet("/files/{itemId}/content", async (string itemId, ISharePointDocumentGateway gateway, CancellationToken ct) =>
        {
            var content = await gateway.DownloadAsync(itemId, ct);
            return content is null
                ? Results.NotFound()
                : Results.File(content.Bytes, content.ContentType, content.FileName);
        });

        return app;
    }
}
