using EDataDoc.Modules.Audit.Application.Ports;

namespace EDataDoc.Modules.Audit.Application;

/// <summary>
/// Service applicatif de lecture du journal (côté P07 / audit).
///
/// Applique la garde d'accès **avant** toute lecture (R-ACC-06, US-003) : un contexte non
/// habilité reçoit <see cref="AuditAccessDeniedException"/> (→ 403) sans qu'aucune entrée ne
/// soit lue ni révélée. Le journal restant en lecture seule côté consommateur, ce service
/// n'expose aucune écriture.
/// </summary>
public sealed class AuditTrailReader
{
    private readonly IAuditTrailStore _store;
    private readonly IAuditReadAuthorization _authorization;

    public AuditTrailReader(IAuditTrailStore store, IAuditReadAuthorization authorization)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _authorization = authorization ?? throw new ArgumentNullException(nameof(authorization));
    }

    public async Task<IReadOnlyList<AuditEventView>> ReadAsync(
        AuditReadContext context,
        AuditTrailQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(query);

        // Garde d'accès d'abord : on ne touche pas au store si l'accès est refusé (pas de fuite).
        var allowed = await _authorization.CanReadAuditTrailAsync(context, cancellationToken);
        if (!allowed)
            throw new AuditAccessDeniedException();

        var events = await _store.QueryAsync(query, cancellationToken);

        var views = new List<AuditEventView>(events.Count);
        foreach (var e in events)
            views.Add(AuditEventView.From(e));

        return views;
    }
}
