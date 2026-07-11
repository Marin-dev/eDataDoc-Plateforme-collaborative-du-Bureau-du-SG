using Edatadoc.Access;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Documents;
using EDataDoc.Modules.Documents.Application;
using EDataDoc.Modules.Mission;
using EDataDoc.Modules.Mission.Domain;
using EDataDoc.Modules.Planning;
using EDataDoc.Modules.Planning.Domain;
using EDataDoc.Modules.Requests;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.SignOff;
using EDataDoc.Modules.SignOff.Application;
using EDataDoc.Modules.SignOff.Domain;

namespace EDataDoc.Api.Adapters;

// ================================================================================================
//  COHÉRENCE MIS-DEMO-01 — Amorce NonProduction de la mission de démonstration PILOTÉE PAR LE VRAI PIPELINE.
//
//  POURQUOI (bug de cohérence humain) : l'ancien seed RÉHYDRATAIT directement le workspace BC-02 à l'état
//  Executed (fixture) SANS artefacts réels, et amorçait chaque BC indépendamment sans les réconcilier :
//    · le compteur « Réunions » de l'Aperçu (BC-02, meetingRefs vides) divergeait de l'onglet Réunions (BC-01) ;
//    · aucun document approuvé n'existait, donc la page SG (/m/missions → listReadyMissions) restait VIDE
//      alors que la mission s'affichait « Executed » ;
//    · l'état « Executed » ne s'appuyait sur AUCUNE version faisant foi signée (garde de transmission jamais exercée).
//
//  CE SEEDER pilote MIS-DEMO-01 de bout en bout via les SERVICES RÉELS DÉJÀ TESTÉS (INVARIANT ADR-001 : aucune
//  logique métier ici, uniquement de la COMPOSITION) :
//    1. Réunions : le workspace est provisionné avec les réunions RÉELLES de l'engagement lié (BC-01) — le
//       compteur Aperçu (BC-02) = l'onglet Réunions (BC-01).
//    2. Demandes : ≥2 demandes rattachées à la mission ; au moins UNE contribution SOUMISE puis VALIDÉE (P03).
//    3. Document : assemblé depuis la contribution validée (BC-04) → soumis au sign-off (BC-05) → APPROUVÉ par P02
//       → package faisant foi attaché au workspace → transition SignedOff → Delivered PASSE la garde réelle
//       (HostMissionTransmissionGuard) → Executed. L'état « Executed » est désormais VRAI, et la page SG voit le
//       document livré.
//
//  Idempotent (ne réamorce pas si le workspace MIS-DEMO-01 existe déjà). Borné NonProduction par l'appelant.
// ================================================================================================
internal static class DemoMissionSeeder
{
    public const string MissionId = "MIS-DEMO-01";
    public const string FallbackEngagementId = "ENG-DEMO-01";

    /// <summary>
    /// Amorce coháerente de MIS-DEMO-01. <paramref name="engagementId"/> = engagement RÉEL du calendrier
    /// (BC-01) portant la mission ; à défaut (hot-reload, engagement déjà présent) repli sur un identifiant
    /// stable. Renvoie <c>true</c> si le workspace a été amorcé, <c>false</c> s'il existait déjà (no-op).
    /// </summary>
    public static bool Seed(
        AccessModule access,
        PlanningModule planning,
        MissionModule mission,
        RequestsModule requests,
        DocumentsModule documents,
        SignOffModule signOff,
        string? engagementId)
    {
        // Idempotence : si le workspace existe déjà (hot-reload), ne rien refaire.
        if (mission.Workspaces.TryGet(EDataDoc.Modules.Mission.Domain.MissionId.Of(MissionId), out _))
            return false;

        // Acteurs serveur simulés : P03 orchestrateur (pivot DataDoc), P02 Bureau du SG (approuve).
        if (!access.Profiles.TryGet("P03", out var p03))
            return false;
        access.Profiles.TryGet("P02", out var p02);

        var resolvedEngagement = engagementId ?? FallbackEngagementId;

        // ── (1) Réunions réelles de l'engagement (BC-01) reflétées dans la projection mission (BC-02) ──────
        // Le workspace est provisionné (factory de domaine testé) avec les meetingRefs RÉELS de l'engagement :
        // le compteur « Réunions » de l'Aperçu (workspace.MeetingRefs.Count) reflète alors le MÊME nombre que
        // l'onglet Réunions (chargé via BC-01). Corrige la synchro BC-01 → BC-02 (A.1 / B.4).
        var meetingRefs = ResolveEngagementMeetingRefs(planning, engagementId);

        var workspace = MissionWorkspace.Provision(
            EDataDoc.Modules.Mission.Domain.MissionId.Of(MissionId),
            EngagementRef.Of(resolvedEngagement),
            ConfidentialityLevel.PublicInternal, // aligné sur l'engagement PublicInternal + report BC-06 (héritage).
            "REP-DEMO-01",
            meetingRefs);
        mission.Workspaces.Save(workspace);

        // ── ADR-037 (R-MTG-03) — HÉRITAGE : la réunion d'ENGAGEMENT de MIS-DEMO-01 est propagée à la mission ──
        // Via le service testé : les réunions de l'engagement source reçoivent le MissionId (deux liens) et
        // sont désormais VISIBLES + GÉRABLES depuis l'espace mission. Le meetingCount (Aperçu) reflète l'union.
        planning.MissionMeetings.PropagateEngagementMeetingsToMission(resolvedEngagement, MissionId);
        // Cohérence meetingCount : la propagation via le service module utilise un no-op RefSink (pas de host
        // wiring dans ce chemin d'amorce) ; on reflète donc explicitement les réunions héritées sur le workspace.
        foreach (var meetingId in meetingRefs)
            SetWorkspaceMeetingRef(mission, meetingId, present: true);

        // ── ADR-037 (R-MTG-04) — CAS 3 : une réunion MISSION-ONLY créée directement sur la mission ──────────
        // Démontre qu'une réunion peut exister sans engagement porteur. Créée via le service testé (P03) ; la
        // référence est reflétée sur le workspace pour garder le meetingCount cohérent (Aperçu = onglet).
        var missionOnly = planning.MissionMeetings.Add(p03, new EDataDoc.Modules.Planning.Application.AddMissionMeetingCommand
        {
            MissionId = MissionId,
            Title = "Point logistique interne (réunion propre à la mission)",
            Start = DateTimeOffset.UtcNow.AddDays(11).AddHours(14),
            End = DateTimeOffset.UtcNow.AddDays(11).AddHours(15),
        });
        if (missionOnly.Success)
            SetWorkspaceMeetingRef(mission, missionOnly.Value!.Id.Value, present: true);

        // ── (2) Demandes rattachées + contribution soumise & VALIDÉE (via SeedInputRequests de l'appelant) ─
        // Les demandes d'inputs (dont ≥2 sur MIS-DEMO-01) et la contribution Finance soumise+validée sont
        // amorcées par l'appelant AVANT/AUTOUR de ce seeder (SeedInputRequests). Le rattachement demande →
        // workspace (compteur « Demandes ») passe par la prise réelle BC-03 → BC-02 (HostMissionRequestLinkPort),
        // et la MÊME source (track / RequestTrackingReader) alimente l'Aperçu ET l'onglet Demandes (B.1).

        // ── (3) Assemblage → sign-off → approbation → livraison → Executed (vrai cycle de vie) ─────────────
        DriveLifecycleThroughRealServices(mission, documents, signOff, p03, p02);
        return true;
    }

    /// <summary>
    /// Reflète (idempotent) la référence d'une réunion sur le workspace de MIS-DEMO-01 via le service testé
    /// BC-02 (<c>MissionWorkspaceService.SetMeetingRef</c>) — garde le meetingCount de l'Aperçu cohérent avec
    /// l'onglet Réunions (union héritées + mission-only, ADR-037). Best-effort (l'amorce ne casse pas dessus).
    /// </summary>
    private static void SetWorkspaceMeetingRef(MissionModule mission, string meetingId, bool present) =>
        mission.Workspace.SetMeetingRef(MissionId, meetingId, present);

    /// <summary>
    /// Réunions RÉELLES de l'engagement lié (BC-01), projetées par identité (schemas-integration.md §BC-01↔BC-02).
    /// Repli VIDE si l'engagement n'est pas résolvable (le seed reste cohérent : 0 = 0).
    /// </summary>
    private static IReadOnlyList<string> ResolveEngagementMeetingRefs(PlanningModule planning, string? engagementId)
    {
        if (string.IsNullOrWhiteSpace(engagementId))
            return Array.Empty<string>();

        EngagementId id;
        try { id = EngagementId.Of(engagementId); }
        catch (PlanningValidationException) { return Array.Empty<string>(); }

        var engagement = planning.Engagements.All().FirstOrDefault(e => e.Id == id);
        return engagement is null
            ? Array.Empty<string>()
            : engagement.Meetings.Select(m => m.Id.Value).ToList();
    }

    /// <summary>
    /// Pilote MIS-DEMO-01 jusqu'à Executed en composant les services RÉELS testés. Chaque étape s'appuie sur un
    /// artefact réel : la garde d'artefact (R-MIS-06) et la garde de transmission (R-SGN-01) sont exercées pour de
    /// vrai. Best-effort : si une pré-condition manque (aucune contribution retenable), la mission reste dans un
    /// état INTERNE COHÉRENT (jamais Executed sans package approuvé livré) — le seed ne force jamais un état faux.
    /// </summary>
    private static void DriveLifecycleThroughRealServices(
        MissionModule mission, DocumentsModule documents, SignOffModule signOff,
        AccessProfile p03, AccessProfile? p02)
    {
        // (a) Assemblage du document final depuis les contributions VALIDÉES (BC-04, US-041).
        var selectable = documents.Consolidation.ListSelectable(
            p03, new ConsolidationQuery { MissionId = MissionId });
        if (!selectable.Success || selectable.Value!.Count == 0)
            return; // pas de contribution retenable : mission cohérente en Provisioned (jamais un faux Executed).

        var assembled = documents.Assembly.Assemble(p03, new AssembleDocumentCommand
        {
            MissionId = MissionId,
            DocumentType = EDataDoc.Modules.Documents.Domain.DocumentType.BriefingNote,
            ContributionIds = selectable.Value!.Select(o => o.ContributionId).ToList(),
        });
        if (!assembled.Success)
            return;

        var finalDocId = assembled.Value!.FinalDocId;
        var versionId = assembled.Value!.VersionId;

        // (b) Soumission au sign-off (BC-04 fige la version → crée un Sign-off réel Requested dans BC-05, US-044/050).
        if (!documents.SignOff.SubmitForSignOff(p03, finalDocId, versionId).Success)
            return;

        // (c) APPROBATION par P02 sur la VERSION EXACTE (BC-05, US-051). Sans P02 disponible, on s'arrête ici :
        //     la mission reste cohérente (document assemblé + sign-off en attente), jamais un Executed non signé.
        if (p02 is null)
            return;
        if (!ApproveExactVersion(signOff, p02, finalDocId, versionId))
            return;

        // (c-bis) RETOUR BC-05 → BC-04 : marquer la version EXACTE « signée » (R-SGN-02). C'est la contrepartie
        //         documentaire de l'approbation prise juste au-dessus : sans elle, la version reste faisant foi
        //         mais NON signée (badge « en attente d'approbation »), et la garde de transmission verrait un
        //         Executed incohérent avec un document jamais approuvé. Après cet appel, `current-versions`
        //         renvoie Approved/Signed/SourceOfTruth cohérent avec l'état Executed atteint plus bas.
        if (!documents.SourceOfTruth.RecordSignOffApproval(finalDocId, versionId).Success)
            return;

        // (d) Transitions RÉELLES via le service gardé (P03). Le workspace a besoin du package faisant foi
        //     (référence BC-04) pour franchir PackageAssembled/AwaitingSignOff (garde d'artefact R-MIS-06) et
        //     pour être visible du SG (R-MIS-04). En intégration réelle, BC-04 attacherait ce package ; ici on
        //     l'attache par identité seule (aucune donnée copiée — G0 q8) avant de piloter la mise à disposition.
        if (!mission.Workspaces.TryGet(EDataDoc.Modules.Mission.Domain.MissionId.Of(MissionId), out var ws))
            return;
        ws.SetPackage(MissionPackage.Create(
            PackageId.Of("PKG-DEMO-01"),
            new[] { FinalDocumentRef.Of(finalDocId) }));
        mission.Workspaces.Save(ws);

        // Séquence légale : Provisioned → InPreparation → PackageAssembled → AwaitingSignOff → SignedOff →
        // Delivered (PASSE la garde de transmission réelle : version faisant foi + Sign-off approuvé) → Executed.
        foreach (var step in new[]
                 {
                     MissionLifecycleStatus.InPreparation,
                     MissionLifecycleStatus.PackageAssembled,
                     MissionLifecycleStatus.AwaitingSignOff,
                     MissionLifecycleStatus.SignedOff,
                     MissionLifecycleStatus.Delivered,
                     MissionLifecycleStatus.Executed,
                 })
        {
            var result = mission.Workspace.Transition(p03, MissionId, step);
            if (!result.Success)
                return; // garde légitime : on s'arrête sur un état cohérent (jamais un saut forcé).
        }
    }

    /// <summary>
    /// Approuve la VERSION EXACTE via le service testé BC-05 (US-051). L'identité du Sign-off est dérivée de la
    /// cible versionnée (RequestApprovalService.BuildSignOffId). Rôle canonique « P0x » attendu par la politique BC-05.
    /// </summary>
    private static bool ApproveExactVersion(SignOffModule signOff, AccessProfile approver, string finalDocId, string versionId)
    {
        var target = SignOffTarget.Create(SignOffTargetKind.FinalDocument, finalDocId, versionId, MissionId);
        var signOffId = RequestApprovalService.BuildSignOffId(target);
        try
        {
            signOff.RecordDecision.DecideAsync(new RecordDecisionCommand
            {
                Actor = ActorContext.FromTrustedSession(
                    approver.ProfileId, SignOffActorMapping.RoleCodeOf(approver.Role), approver.Role.ToString()),
                SignOffId = signOffId,
                Verdict = ApprovalVerdict.Approve,
            }).GetAwaiter().GetResult();
            return true;
        }
        catch (Exception ex) when (
            ex is SignOffValidationException or SignOffStateException or SignOffAuthorizationException)
        {
            // Sign-off introuvable / déjà décidé / non autorisé : idempotent — on ne casse pas le seed.
            return false;
        }
    }
}
