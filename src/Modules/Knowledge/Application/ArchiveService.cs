using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Knowledge.Domain;
using EDataDoc.Modules.Knowledge.Infrastructure;

namespace EDataDoc.Modules.Knowledge.Application;

/// <summary>
/// Service applicatif US-073 : archiver une mission dans une archive PRÉSERVANTE (source of record).
///
/// Chaîne de gardes (toutes CÔTÉ SERVEUR) :
///   1. Autorisation rôle P03/P07 (<see cref="KnowledgeCommandPolicy.CanArchive"/>) ; sinon 403 journalisé.
///   2. Autorisation sur la mission (port BC-08) ; sinon 403 NEUTRE journalisé.
///   3. R-ARC-01 / R-MIS-03 : la mission doit être <c>Executed</c> (port BC-02) ET un Mission Report doit
///      exister (référentiel BC-06) ; sinon blocage serveur + journalisation, aucune archive créée.
///   4. Anti-doublon : refus si la mission est déjà archivée (idempotence, immuabilité).
///
/// Ordonnancement (atomicité) : le lien calendaire est redirigé (port BC-01/BC-02) AVANT de committer
/// l'archive. Si la redirection échoue (service calendrier indisponible), on abandonne SANS créer d'archive
/// (« aucune archive partielle »). L'archive naît immuable (R-ARC-02), classification préservée, rétention 10 ans.
///
/// Résidu documenté (MVP en mémoire) : si la sauvegarde de l'archive échoue APRÈS une redirection réussie,
/// la redirection peut rester pendante ; l'adaptateur réel (EF Core + outbox) rendra l'ensemble transactionnel.
/// </summary>
public sealed class ArchiveService
{
    private readonly IArchivedMissionStore _archives;
    private readonly IMissionReportStore _reports;
    private readonly IMissionArchivalContextProvider _missions;
    private readonly ICalendarLinkRedirector _calendar;
    private readonly IMissionAccessPolicy _access;
    private readonly IKnowledgeIdFactory _ids;
    private readonly IKnowledgeAuditSink _audit;
    private readonly IClock _clock;

    public ArchiveService(
        IArchivedMissionStore archives, IMissionReportStore reports, IMissionArchivalContextProvider missions,
        ICalendarLinkRedirector calendar, IMissionAccessPolicy access, IKnowledgeIdFactory ids,
        IKnowledgeAuditSink audit, IClock clock)
    {
        _archives = archives ?? throw new ArgumentNullException(nameof(archives));
        _reports = reports ?? throw new ArgumentNullException(nameof(reports));
        _missions = missions ?? throw new ArgumentNullException(nameof(missions));
        _calendar = calendar ?? throw new ArgumentNullException(nameof(calendar));
        _access = access ?? throw new ArgumentNullException(nameof(access));
        _ids = ids ?? throw new ArgumentNullException(nameof(ids));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public KnowledgeResult<ArchivedMissionView> Archive(AccessProfile actor, string missionId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        MissionRef mission;
        try { mission = MissionRef.Of(missionId); }
        catch (KnowledgeValidationException ex) { return KnowledgeResult<ArchivedMissionView>.Invalid(ex.Field, ex.Message); }

        // 1. Autorisation rôle.
        if (!KnowledgeCommandPolicy.CanArchive(actor.Role))
        {
            Deny(actor, mission.Value, "MissionArchiveAttempt", "SecurityEvent:UnauthorizedArchive");
            return KnowledgeResult<ArchivedMissionView>.Forbidden();
        }
        // 2. Autorisation sur la mission (P03 autorisé, ou P07 admin).
        if (!_access.IsAuthorizedOnMission(actor, mission))
        {
            Deny(actor, mission.Value, "MissionArchiveAttempt", "SecurityEvent:MissionAccessDenied");
            return KnowledgeResult<ArchivedMissionView>.Forbidden();
        }

        // 3. Préconditions R-ARC-01 / R-MIS-03 (port BC-02 + référentiel report BC-06).
        MissionArchivalContext? ctx;
        try { ctx = _missions.GetArchivalContext(mission); }
        catch (KnowledgeStoreUnavailableException) { return KnowledgeResult<ArchivedMissionView>.Unavailable(); }

        if (ctx is null || !ctx.IsExecuted)
        {
            Deny(actor, mission.Value, "MissionArchiveAttempt", "SecurityEvent:MissionNotExecuted");
            return KnowledgeResult<ArchivedMissionView>.Conflict("Archivage interdit : la mission n'a pas été exécutée (R-ARC-01/R-MIS-03).");
        }
        if (!_reports.TryGetByMission(mission, out _))
        {
            Deny(actor, mission.Value, "MissionArchiveAttempt", "SecurityEvent:MissionReportMissing");
            return KnowledgeResult<ArchivedMissionView>.Conflict("Archivage interdit : aucun Mission Report n'existe (R-ARC-01/R-MIS-03).");
        }

        // 4. Anti-doublon (immuabilité — une mission ne s'archive qu'une fois).
        if (_archives.ExistsForMission(mission))
            return KnowledgeResult<ArchivedMissionView>.Conflict("La mission est déjà archivée.");

        var archiveId = ArchiveId.Of(_ids.NewArchiveId());

        // Redirection du lien calendaire AVANT commit (atomicité : pas d'archive partielle si indisponible).
        bool redirected;
        try { redirected = _calendar.RedirectToArchive(mission, archiveId); }
        catch (KnowledgeStoreUnavailableException) { return KnowledgeResult<ArchivedMissionView>.Unavailable(); }
        if (!redirected)
            return KnowledgeResult<ArchivedMissionView>.Unavailable();

        var finalDocs = (ctx.FinalDocumentRefs ?? Array.Empty<string>()).Select(FinalDocumentRef.Of);
        var archive = ArchivedMission.Create(archiveId, mission, ctx.Confidentiality, finalDocs, actor.ProfileId, _clock.UtcNow);

        try { _archives.Save(archive); }
        catch (KnowledgeStoreUnavailableException) { return KnowledgeResult<ArchivedMissionView>.Unavailable(); }

        _audit.Record(new KnowledgeAuditEntry(
            _clock.UtcNow, actor.ProfileId, "MissionArchived", archive.Id.Value, "Recorded",
            $"mission={mission.Value};retentionYears={ArchivedMission.RetentionYears};calendarRedirected=true"));

        return KnowledgeResult<ArchivedMissionView>.Ok(ToView(archive));
    }

    /// <summary>
    /// R-ARC-02 : une Archived Mission est IMMUABLE. Aucune commande de modification n'existe ; toute tentative
    /// est refusée côté serveur et journalisée (abuse case US-073). Cette méthode matérialise ce refus explicite.
    /// </summary>
    public KnowledgeResult AttemptModify(AccessProfile actor, string archiveId)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArchiveId id;
        try { id = ArchiveId.Of(archiveId); }
        catch (KnowledgeValidationException ex) { return KnowledgeResult.Invalid(ex.Field, ex.Message); }

        if (!_archives.TryGet(id, out _))
            return KnowledgeResult.NotFound();

        Deny(actor, id.Value, "ArchiveModifyAttempt", "SecurityEvent:ArchiveImmutable");
        return KnowledgeResult.Forbidden("Une archive préservante n'est pas modifiable (R-ARC-02).");
    }

    /// <summary>
    /// Indique si une mission possède déjà une archive préservante (US-073, sert l'état de l'écran de clôture :
    /// bouton « Archiver » remplacé par le statut « Archivée »). Autorisation mission requise (refus NEUTRE si
    /// non habilité, aucune fuite d'existence). Lecture pure : aucune écriture, aucune trace superflue.
    /// </summary>
    public KnowledgeResult<bool> IsArchived(AccessProfile actor, string missionId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        MissionRef mission;
        try { mission = MissionRef.Of(missionId); }
        catch (KnowledgeValidationException ex) { return KnowledgeResult<bool>.Invalid(ex.Field, ex.Message); }

        if (!_access.IsAuthorizedOnMission(actor, mission))
        {
            Deny(actor, mission.Value, "ArchiveStatusAttempt", "SecurityEvent:MissionAccessDenied");
            return KnowledgeResult<bool>.Forbidden();
        }

        bool exists;
        try { exists = _archives.ExistsForMission(mission); }
        catch (KnowledgeStoreUnavailableException) { return KnowledgeResult<bool>.Unavailable(); }

        return KnowledgeResult<bool>.Ok(exists);
    }

    /// <summary>Lecture d'une archive (source of record). Autorisation mission requise (non-divulgation si non habilité).</summary>
    public KnowledgeResult<ArchivedMissionView> Get(AccessProfile actor, string archiveId)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArchiveId id;
        try { id = ArchiveId.Of(archiveId); }
        catch (KnowledgeValidationException ex) { return KnowledgeResult<ArchivedMissionView>.Invalid(ex.Field, ex.Message); }

        if (!_archives.TryGet(id, out var archive))
            return KnowledgeResult<ArchivedMissionView>.NotFound();

        if (!_access.IsAuthorizedOnMission(actor, archive.Mission))
        {
            Deny(actor, id.Value, "ArchiveReadAttempt", "SecurityEvent:MissionAccessDenied");
            return KnowledgeResult<ArchivedMissionView>.NotFound(); // refus NEUTRE (indistinguable d'absent).
        }
        return KnowledgeResult<ArchivedMissionView>.Ok(ToView(archive));
    }

    private static ArchivedMissionView ToView(ArchivedMission a) =>
        new(a.Id.Value, a.Mission.Value, a.Confidentiality, a.FinalDocuments.Count, a.ArchivedBy, a.ArchivedAt,
            a.CalendarLinkRedirected, ArchivedMission.RetentionYears);

    private void Deny(AccessProfile actor, string? target, string evt, string detail) =>
        _audit.Record(new KnowledgeAuditEntry(_clock.UtcNow, actor.ProfileId, evt, target, "Denied", detail));
}
