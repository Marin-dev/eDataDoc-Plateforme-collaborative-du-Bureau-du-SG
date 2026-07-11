using Edatadoc.Access.Domain;
using EDataDoc.Modules.Planning;
using EDataDoc.Modules.Planning.Application;
using EDataDoc.Modules.Planning.Domain;
using EDataDoc.Modules.Planning.Infrastructure;

namespace EDataDoc.Modules.Planning.Tests.Tests;

/// <summary>
/// Double du port BC-02 (ADR-037) : enregistre les Register/Unregister de références de réunion, pour prouver
/// que le <c>meetingCount</c> de l'espace mission (union) est tenu cohérent à l'ajout/suppression/propagation.
/// </summary>
public sealed class RecordingMissionMeetingRefSink : IMissionMeetingRefSink
{
    public List<(string MissionId, string MeetingId)> Registered { get; } = new();
    public List<(string MissionId, string MeetingId)> Unregistered { get; } = new();
    public void Register(string missionId, string meetingId) => Registered.Add((missionId, meetingId));
    public void Unregister(string missionId, string meetingId) => Unregistered.Add((missionId, meetingId));
}

/// <summary>
/// T-MTG-01 / ADR-037 — Réunion à deux liens (Engagement ET/OU Mission), gestion depuis l'espace mission.
/// Couvre : invariant R-MTG-01 (au moins un lien), R-MTG-03 (propagation au provisioning), R-MTG-04
/// (mission-only), liste UNION, cloisonnement/abuse (rôle non habilité), cohérence meetingCount (RefSink).
/// </summary>
public static class TMtg01MissionMeetingsTests
{
    private static readonly DateTimeOffset S = new(2026, 9, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset E = new(2026, 9, 1, 10, 0, 0, TimeSpan.Zero);

    public static void Run(TestRunner t)
    {
        t.Section("T-MTG-01 — Réunion Engagement/Mission (ADR-037)");

        // R-MTG-01 : une réunion sans AUCUN lien est un état illégal (rejet en fabrique).
        {
            var slot = MeetingSlot.Create(S, E);
            var rejected = false;
            try { Meeting.Create(MeetingId.Of("MTG-X"), engagementId: null, missionId: null, "Sans lien", slot); }
            catch (PlanningValidationException ex) { rejected = ex.Field == "link"; }
            t.Check("R-MTG-01 : réunion sans lien refusée (champ link)", rejected);
        }

        // R-MTG-02/01 : engagement-only et mission-only sont des états VALIDES.
        {
            var slot = MeetingSlot.Create(S, E);
            var engOnly = Meeting.Create(MeetingId.Of("MTG-EO"), EngagementId.Of("ENG-1"), missionId: null, "Eng-only", slot);
            var misOnly = Meeting.Create(MeetingId.Of("MTG-MO"), engagementId: null, MeetingMissionId.Of("MIS-1"), "Mis-only", slot);
            t.Check("Engagement-only valide (R-MTG-02)", engOnly.EngagementId is not null && engOnly.MissionId is null);
            t.Check("Mission-only valide (R-MTG-04)", misOnly.MissionId is not null && misOnly.EngagementId is null);
        }

        // R-MTG-03 : propagation — les réunions de l'engagement héritent du MissionId (deux liens), idempotent.
        {
            var ctx = new TestContext();
            var support = TestContext.Profile(Role.P05_Support);
            var eng = ctx.Seed("Mission diplomatique", ConfidentialityLevel.PublicInternal, S, E.AddDays(2));
            ctx.Module.Meetings.Add(support, new AddMeetingCommand { EngagementId = eng.Id.Value, Title = "R1", Start = S, End = E });

            var prop = ctx.Module.MissionMeetings.PropagateEngagementMeetingsToMission(eng.Id.Value, "MIS-1");
            t.Check("Propagation réussie", prop.Success);

            ctx.Store.TryGet(eng.Id, out var persisted);
            t.Check("R-MTG-03 : la réunion porte désormais les DEUX liens",
                persisted.Meetings[0].EngagementId == eng.Id && persisted.Meetings[0].MissionId == MeetingMissionId.Of("MIS-1"));
            t.Check("MeetingLinkedToMission journalisé (BC-10)", ctx.Audit.Has("MeetingLinkedToMission", "Recorded"));

            // Idempotence : re-propager la même mission ne journalise pas de nouveau lien.
            var before = ctx.Audit.Entries.Count(x => x.Event == "MeetingLinkedToMission");
            ctx.Module.MissionMeetings.PropagateEngagementMeetingsToMission(eng.Id.Value, "MIS-1");
            var after = ctx.Audit.Entries.Count(x => x.Event == "MeetingLinkedToMission");
            t.Check("Propagation idempotente (aucun re-lien)", before == after);
        }

        // R-MTG-04 + liste UNION : une réunion mission-only est listée avec l'héritée.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            var support = TestContext.Profile(Role.P05_Support);
            var eng = ctx.Seed("Mission", ConfidentialityLevel.PublicInternal, S, E.AddDays(2));
            ctx.Module.Meetings.Add(support, new AddMeetingCommand { EngagementId = eng.Id.Value, Title = "Héritée", Start = S, End = E });
            ctx.Module.MissionMeetings.PropagateEngagementMeetingsToMission(eng.Id.Value, "MIS-2");

            var added = ctx.Module.MissionMeetings.Add(p03, new AddMissionMeetingCommand
            { MissionId = "MIS-2", Title = "Mission-only", Start = S.AddHours(2), End = E.AddHours(2) });
            t.Check("R-MTG-04 : réunion mission-only créée", added.Success);
            t.Check("Réunion mission-only sans engagement", added.Value!.EngagementId is null && added.Value!.MissionId == MeetingMissionId.Of("MIS-2"));

            var list = ctx.Module.MissionMeetings.List(p03, "MIS-2");
            t.Check("Liste UNION = héritée + mission-only", list.Success && list.Value!.Count == 2);
            t.Check("L'union distingue mission-only (IsMissionOnly)", list.Value!.Count(i => i.IsMissionOnly) == 1);
            t.Check("Ajout mission-only journalisé", ctx.Audit.Has("MissionMeetingAdded", "Recorded"));
        }

        // Abuse : un rôle non habilité (P06) ne peut ni ajouter ni supprimer une réunion de mission.
        {
            var ctx = new TestContext();
            var p06 = TestContext.Profile(Role.P06_MissionHRFinance);

            var add = ctx.Module.MissionMeetings.Add(p06, new AddMissionMeetingCommand
            { MissionId = "MIS-3", Title = "X", Start = S, End = E });
            var remove = ctx.Module.MissionMeetings.Remove(p06, "MIS-3", "whatever");

            t.Check("P06 ajout réunion mission → refusé serveur", add.Failure == FailureKind.Forbidden);
            t.Check("P06 suppression réunion mission → refusé serveur", remove.Failure == FailureKind.Forbidden);
            t.Check("Tentatives journalisées (événement de sécurité)", ctx.Audit.HasSecurityEvent("UnauthorizedMeetingOp"));
        }

        // Suppression : seule une réunion MISSION-ONLY se supprime depuis la mission ; une héritée → 404 neutre.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            var support = TestContext.Profile(Role.P05_Support);
            var eng = ctx.Seed("Mission", ConfidentialityLevel.PublicInternal, S, E.AddDays(2));
            var inherited = ctx.Module.Meetings.Add(support, new AddMeetingCommand { EngagementId = eng.Id.Value, Title = "Héritée", Start = S, End = E }).Value!;
            ctx.Module.MissionMeetings.PropagateEngagementMeetingsToMission(eng.Id.Value, "MIS-4");
            var missionOnly = ctx.Module.MissionMeetings.Add(p03, new AddMissionMeetingCommand
            { MissionId = "MIS-4", Title = "Mission-only", Start = S.AddHours(2), End = E.AddHours(2) }).Value!;

            var removeInherited = ctx.Module.MissionMeetings.Remove(p03, "MIS-4", inherited.Id.Value);
            t.Check("Réunion héritée non supprimable depuis la mission (404 neutre)", removeInherited.Failure == FailureKind.NotFound);

            var removeMissionOnly = ctx.Module.MissionMeetings.Remove(p03, "MIS-4", missionOnly.Id.Value);
            t.Check("Réunion mission-only supprimée", removeMissionOnly.Success);
            var list = ctx.Module.MissionMeetings.List(p03, "MIS-4");
            t.Check("Après suppression, seule l'héritée reste dans l'union", list.Value!.Count == 1 && !list.Value![0].IsMissionOnly);
        }

        // Cohérence meetingCount (prise BC-01 → BC-02) : ajout/propagation Register, suppression Unregister.
        {
            var audit = new RecordingPlanningAuditSink();
            var clock = new FakeClock();
            var store = new InMemoryEngagementStore();
            var refSink = new RecordingMissionMeetingRefSink();
            var module = new PlanningModule(audit, clock, store, missionMeetingRefSink: refSink);
            var p03 = TestContext.Profile(Role.P03_DSG);
            var support = TestContext.Profile(Role.P05_Support);

            var eng = Engagement.Register(EngagementId.Of("ENG-RS"), "Mission", EngagementType.Meeting,
                "France", "Paris", DateRange.Create(S, E.AddDays(2)), ConfidentialityLevel.PublicInternal);
            store.Save(eng);
            module.Meetings.Add(support, new AddMeetingCommand { EngagementId = "ENG-RS", Title = "Héritée", Start = S, End = E });

            module.MissionMeetings.PropagateEngagementMeetingsToMission("ENG-RS", "MIS-RS");
            t.Check("Propagation → Register de la réunion héritée (meetingCount union)", refSink.Registered.Any(r => r.MissionId == "MIS-RS"));

            var mo = module.MissionMeetings.Add(p03, new AddMissionMeetingCommand
            { MissionId = "MIS-RS", Title = "Mission-only", Start = S.AddHours(2), End = E.AddHours(2) }).Value!;
            t.Check("Ajout mission-only → Register (meetingCount union)", refSink.Registered.Any(r => r.MeetingId == mo.Id.Value));

            module.MissionMeetings.Remove(p03, "MIS-RS", mo.Id.Value);
            t.Check("Suppression mission-only → Unregister (meetingCount union)", refSink.Unregistered.Any(u => u.MeetingId == mo.Id.Value));
        }

        // Édition : intitulé mission-only mis à jour (neutralisé) ; créneau incohérent refusé.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            var m = ctx.Module.MissionMeetings.Add(p03, new AddMissionMeetingCommand
            { MissionId = "MIS-5", Title = "Avant", Start = S, End = E }).Value!;

            var upd = ctx.Module.MissionMeetings.Update(p03, new UpdateMissionMeetingCommand
            { MissionId = "MIS-5", MeetingId = m.Id.Value, Title = "Après", Start = S, End = E });
            t.Check("Édition mission-only réussie", upd.Success && upd.Value!.Title == "Après");

            var bad = ctx.Module.MissionMeetings.Update(p03, new UpdateMissionMeetingCommand
            { MissionId = "MIS-5", MeetingId = m.Id.Value, Title = "X", Start = E, End = S });
            t.Check("Créneau incohérent refusé (slot)", bad.Failure == FailureKind.Validation && bad.Field == "slot");
        }
    }
}
