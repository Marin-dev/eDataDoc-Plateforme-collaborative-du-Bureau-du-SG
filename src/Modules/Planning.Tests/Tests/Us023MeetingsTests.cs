using Edatadoc.Access.Domain;
using EDataDoc.Modules.Planning.Application;

namespace EDataDoc.Modules.Planning.Tests.Tests;

/// <summary>US-023 — Ajouter et gérer les réunions d'une mission [INTÉGRATION BC-02].</summary>
public static class Us023MeetingsTests
{
    private static readonly DateTimeOffset Slot1Start = new(2026, 9, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Slot1End = new(2026, 9, 1, 10, 0, 0, TimeSpan.Zero);

    public static void Run(TestRunner t)
    {
        t.Section("US-023 — Ajouter et gérer les réunions d'une mission");

        // Scenario: Ajout nominal d'une réunion (P03).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            var eng = ctx.Seed("Mission diplomatique", ConfidentialityLevel.PublicInternal, Slot1Start, Slot1End.AddDays(1));

            var result = ctx.Module.Meetings.Add(p03, new AddMeetingCommand
            {
                EngagementId = eng.Id.Value,
                Title = "Réunion d'ouverture",
                Start = Slot1Start,
                End = Slot1End,
            });

            t.Check("Réunion ajoutée", result.Success);
            ctx.Store.TryGet(eng.Id, out var persisted);
            t.Check("Réunion rattachée à l'engagement (R-MTG-02)", persisted.Meetings.Count == 1);
            t.Check("Réunion porte l'EngagementId, pas encore de MissionId (R-MTG-02)",
                persisted.Meetings[0].EngagementId == eng.Id && persisted.Meetings[0].MissionId is null);
            t.Check("Ajout journalisé (qui, quand, quelle mission)", ctx.Audit.Has("MeetingAdded", "Recorded"));

            // Apparaît dans le calendrier selon sa classification (compteur de réunions).
            var cal = ctx.Module.Calendar.GetCalendar(p03,
                new DateTimeOffset(2026, 8, 1, 0, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 10, 1, 0, 0, 0, TimeSpan.Zero));
            t.Check("La réunion se reflète dans le calendrier", cal.Value!.Single(i => i.EngagementId == eng.Id.Value).MeetingCount == 1);
        }

        // Scenario: Validation - créneau invalide (heure de fin avant début).
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            var eng = ctx.Seed("Mission", ConfidentialityLevel.PublicInternal, Slot1Start, Slot1End.AddDays(1));

            var result = ctx.Module.Meetings.Add(p05, new AddMeetingCommand
            {
                EngagementId = eng.Id.Value,
                Title = "Créneau incohérent",
                Start = Slot1End,
                End = Slot1Start,
            });

            t.Check("Créneau invalide → refusé", !result.Success);
            t.Check("Erreur de champ sur le créneau (slot)", result.Field == "slot");
        }

        // Scenario: Abuse - rôle non autorisé (P06) tente d'ajouter/supprimer une réunion.
        {
            var ctx = new TestContext();
            var p06 = TestContext.Profile(Role.P06_MissionHRFinance);
            var eng = ctx.Seed("Mission", ConfidentialityLevel.PublicInternal, Slot1Start, Slot1End.AddDays(1));

            var add = ctx.Module.Meetings.Add(p06, new AddMeetingCommand
            { EngagementId = eng.Id.Value, Title = "X", Start = Slot1Start, End = Slot1End });
            var remove = ctx.Module.Meetings.Remove(p06, eng.Id.Value, "whatever");

            t.Check("P06 ajout réunion → refusé serveur", add.Failure == FailureKind.Forbidden);
            t.Check("P06 suppression réunion → refusé serveur", remove.Failure == FailureKind.Forbidden);
            t.Check("Tentatives journalisées (événement de sécurité)", ctx.Audit.HasSecurityEvent("UnauthorizedMeetingOp"));
        }

        // Scenario: Abuse - neutralisation XSS dans l'intitulé de réunion.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            var eng = ctx.Seed("Mission", ConfidentialityLevel.PublicInternal, Slot1Start, Slot1End.AddDays(1));

            var result = ctx.Module.Meetings.Add(p03, new AddMeetingCommand
            { EngagementId = eng.Id.Value, Title = "<script>steal()</script>Brief", Start = Slot1Start, End = Slot1End });

            t.Check("Réunion acceptée", result.Success);
            // Doctrine R-G5-01 / ADR-0001 : stockage BRUT/canonique, échappement au sink de sortie.
            t.Check("L'intitulé est stocké brut (canonique, sans double-encodage)",
                result.Value!.Title == "<script>steal()</script>Brief");
            var jsonOut = System.Text.Json.JsonSerializer.Serialize(new { title = result.Value!.Title });
            t.Check("Sortie JSON : <script> échappé (inerte au transport)", !jsonOut.Contains("<script>"));
        }

        // Scenario: La suppression d'une réunion n'affecte pas les autres.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            var eng = ctx.Seed("Mission multi-réunions", ConfidentialityLevel.PublicInternal, Slot1Start, Slot1End.AddDays(2));

            var m1 = ctx.Module.Meetings.Add(p03, new AddMeetingCommand
            { EngagementId = eng.Id.Value, Title = "R1", Start = Slot1Start, End = Slot1End }).Value!;
            ctx.Module.Meetings.Add(p03, new AddMeetingCommand
            { EngagementId = eng.Id.Value, Title = "R2", Start = Slot1Start.AddDays(1), End = Slot1End.AddDays(1) });

            var removed = ctx.Module.Meetings.Remove(p03, eng.Id.Value, m1.Id.Value);
            ctx.Store.TryGet(eng.Id, out var persisted);
            t.Check("Suppression réussie", removed.Success);
            t.Check("Les autres réunions sont conservées", persisted.Meetings.Count == 1 && persisted.Meetings[0].Title == "R2");
        }

        // Scenario: État Vide (aucune réunion).
        {
            var ctx = new TestContext();
            var eng = ctx.Seed("Mission sans réunion", ConfidentialityLevel.PublicInternal, Slot1Start, Slot1End.AddDays(1));
            ctx.Store.TryGet(eng.Id, out var persisted);
            t.Check("État Vide : la mission ne contient aucune réunion", persisted.Meetings.Count == 0);
        }

        // Scenario: État Erreur (service indisponible), aucune donnée perdue.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            var eng = ctx.Seed("Mission", ConfidentialityLevel.PublicInternal, Slot1Start, Slot1End.AddDays(1));
            ctx.Store.SimulateUnavailable = true;

            var result = ctx.Module.Meetings.Add(p03, new AddMeetingCommand
            { EngagementId = eng.Id.Value, Title = "R", Start = Slot1Start, End = Slot1End });

            t.Check("Service indisponible → état Erreur (reprise)", result.Failure == FailureKind.Unavailable);
        }
    }
}
