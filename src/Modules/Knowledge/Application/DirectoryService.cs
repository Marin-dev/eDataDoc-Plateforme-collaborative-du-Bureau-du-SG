using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Knowledge.Domain;
using EDataDoc.Modules.Knowledge.Infrastructure;

namespace EDataDoc.Modules.Knowledge.Application;

/// <summary>
/// Service applicatif O4 : Annuaires — répertoires filtrables Contacts / Hôtels (spec
/// 02-ui/ecrans/knowledge-centre-datadoc-wall.md).
///
/// Gardes (toutes CÔTÉ SERVEUR) :
///   - <b>Lecture</b> : le répertoire ne matérialise QUE les entrées habilitées pour l'Access Profile
///     courant (cloisonnement R-ACC-04 / R-SRC-02 via <see cref="IKnowledgeAccessPolicy"/>, refus par
///     défaut). Une entrée hors périmètre N'EXISTE PAS dans la réponse (données personnelles des Contacts —
///     RGPD). Le filtre léger (non-IA) s'applique CÔTÉ DONNÉES AUTORISÉES uniquement.
///   - <b>Écriture</b> : la gestion (ajout / mise à jour) est réservée P05/P07
///     (<see cref="KnowledgeCommandPolicy.CanManageDirectory"/>) ; sinon 403 NEUTRE journalisé (abuse case).
///     Champs libres NEUTRALISÉS/bornés au domaine (anti-XSS au sink) ; modification tracée (BC-10).
/// </summary>
public sealed class DirectoryService
{
    private readonly IDirectoryStore _store;
    private readonly IKnowledgeAccessPolicy _access;
    private readonly IKnowledgeIdFactory _ids;
    private readonly IKnowledgeAuditSink _audit;
    private readonly IClock _clock;

    public DirectoryService(
        IDirectoryStore store, IKnowledgeAccessPolicy access, IKnowledgeIdFactory ids,
        IKnowledgeAuditSink audit, IClock clock)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _access = access ?? throw new ArgumentNullException(nameof(access));
        _ids = ids ?? throw new ArgumentNullException(nameof(ids));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>Liste un répertoire (O4) : entrées habilitées d'un type donné, après filtre léger côté données autorisées.</summary>
    public KnowledgeResult<DirectoryView> ListDirectory(AccessProfile actor, DirectoryQuery query)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(query);

        IReadOnlyList<DirectoryEntry> all;
        try { all = _store.All(); }
        catch (KnowledgeStoreUnavailableException) { return KnowledgeResult<DirectoryView>.Unavailable(); }

        var term = query.Filter?.Trim();
        var entries = all
            .Where(e => e.Kind == query.Kind)
            // Cloisonnement AVANT filtre léger (le filtre ne s'applique qu'aux données déjà autorisées).
            .Where(e => _access.CanAccess(actor, e.Department, e.Confidentiality))
            .Where(e => string.IsNullOrWhiteSpace(term) || Matches(e, term!))
            .OrderBy(e => e.Name, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(e => e.Id.Value, StringComparer.Ordinal)
            .Select(ToView)
            .ToList();

        return KnowledgeResult<DirectoryView>.Ok(new DirectoryView(query.Kind, entries));
    }

    /// <summary>
    /// Ajoute ou met à jour une entrée d'annuaire (O4). Garde de rôle P05/P07 (403 neutre + journalisé sinon).
    /// Un <c>EntryId</c> fourni cible une mise à jour ; absent, une création (identité serveur). Modification tracée BC-10.
    /// </summary>
    public KnowledgeResult<DirectoryEntryView> Upsert(AccessProfile actor, UpsertDirectoryEntryCommand command)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        // 1. Autorisation rôle (garde serveur) — refus NEUTRE journalisé (abuse case).
        if (!KnowledgeCommandPolicy.CanManageDirectory(actor.Role))
        {
            Deny(actor, command.EntryId, "DirectoryManageAttempt", "SecurityEvent:UnauthorizedDirectoryManage");
            return KnowledgeResult<DirectoryEntryView>.Forbidden();
        }

        // 2. Construction du read model (sanitize/borne au domaine) — validation → 422 avec champ.
        DirectoryEntry entry;
        var isCreation = string.IsNullOrWhiteSpace(command.EntryId);
        try
        {
            var id = DirectoryEntryId.Of(isCreation ? _ids.NewDirectoryEntryId() : command.EntryId!);
            var department = string.IsNullOrWhiteSpace(command.DepartmentCode) ? null : Department.Of(command.DepartmentCode);

            entry = command.Kind == DirectoryEntryKind.Contact
                ? DirectoryEntry.CreateContact(id, command.Name, command.Role, command.Organization, command.Email,
                    command.Phone, command.Country, command.Confidentiality, department, command.Tags)
                : DirectoryEntry.CreateHotel(id, command.Name, command.City, command.Country, command.ContactPhone,
                    command.Notes, command.Confidentiality, department, command.Tags);
        }
        catch (KnowledgeValidationException ex) { return KnowledgeResult<DirectoryEntryView>.Invalid(ex.Field, ex.Message); }
        catch (ArgumentException ex) { return KnowledgeResult<DirectoryEntryView>.Invalid("department", ex.Message); }

        // 3. Persistance.
        try { _store.Save(entry); }
        catch (KnowledgeStoreUnavailableException) { return KnowledgeResult<DirectoryEntryView>.Unavailable(); }

        _audit.Record(new KnowledgeAuditEntry(
            _clock.UtcNow, actor.ProfileId, isCreation ? "DirectoryEntryAdded" : "DirectoryEntryUpdated",
            entry.Id.Value, "Recorded", $"kind={entry.Kind};confidentiality={entry.Confidentiality}"));

        return KnowledgeResult<DirectoryEntryView>.Ok(ToView(entry));
    }

    /// <summary>Filtre léger non-IA : correspondance insensible à la casse sur les champs présentationnels de l'entrée.</summary>
    private static bool Matches(DirectoryEntry e, string term)
    {
        bool Has(string? field) => field is not null && field.Contains(term, StringComparison.CurrentCultureIgnoreCase);
        return Has(e.Name) || Has(e.Role) || Has(e.Organization) || Has(e.City) || Has(e.Country)
            || Has(e.Email) || e.Tags.Any(t => t.Contains(term, StringComparison.CurrentCultureIgnoreCase));
    }

    internal static DirectoryEntryView ToView(DirectoryEntry e) =>
        new(e.Id.Value, e.Kind, e.Name, e.Role, e.Organization, e.Email, e.Phone, e.City, e.ContactPhone,
            e.Notes, e.Country, e.Confidentiality, e.Department?.Code, e.Tags);

    private void Deny(AccessProfile actor, string? target, string evt, string detail) =>
        _audit.Record(new KnowledgeAuditEntry(_clock.UtcNow, actor.ProfileId, evt, target, "Denied", detail));
}
