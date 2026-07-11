using EDataDoc.Modules.Notifications.Application;
using EDataDoc.Modules.Notifications.Application.Ports;
using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Notifications.Tests.Tests;

/// <summary>
/// US-037 — Notifier (plateforme) demandes, soumissions et échéances [INTÉGRATION inter-BC : BC-03].
/// Couvre : demande reçue, échéance approchante (RequestDeadlineApproaching), non-fuite inter-Department,
/// aucun contenu sensible ni incitation à sortir de l'outil, état vide, idempotence (exactly-once).
///
/// Intégration BC-03 : les événements de BC-03 sont simulés via <see cref="EmitNotificationCommand"/>
/// (contrat d'entrée de BC-09). Le code de BC-03 n'est PAS modifié par cette lane.
/// </summary>
public static class Us037NotifyRequestsTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-037 — Notifier demandes / soumissions / échéances [int. BC-03]");

        // Scenario: Notification nominale - demande reçue (côté contributeur Department A).
        {
            var ctx = new NotificationTestContext();
            ctx.EmitScope("req-A", "InputRequestReceived", "M1", "Mission Alpha", "BC-03", "DeptA").GetAwaiter().GetResult();

            var groups = Read(ctx, "P04-A");
            var view = groups.SelectMany(g => g.Notifications).SingleOrDefault();
            t.Check("Le contributeur autorisé de Department A reçoit « demande reçue »", view?.TypeCode == "InputRequestReceived");
            t.Check("La notification est regroupée sous la mission concernée", groups.SingleOrDefault()?.MissionId == "M1");
            t.Check("Le libellé ne contient aucun contenu sensible (métadonnée mission)", view?.MissionLabel == "Mission Alpha");
        }

        // Scenario: Notification échéance approchante (RequestDeadlineApproaching).
        {
            var ctx = new NotificationTestContext();
            ctx.EmitScope("deadline-A", "RequestDeadlineApproaching", "M1", "Mission Alpha", "BC-03", "DeptA").GetAwaiter().GetResult();
            var view = Read(ctx, "P04-A").SelectMany(g => g.Notifications).SingleOrDefault();
            t.Check("Une notification d'échéance est émise aux contributeurs autorisés de Department A",
                view?.TypeCode == "RequestDeadlineApproaching");
        }

        // Scenario: Non-fuite inter-Department — demande adressée à Department B seulement.
        {
            var ctx = new NotificationTestContext();
            ctx.EmitScope("req-B", "InputRequestReceived", "M2", "Mission Beta", "BC-03", "DeptB").GetAwaiter().GetResult();

            var aGroups = Read(ctx, "P04-A");
            t.Check("Aucun contributeur de Department A ne reçoit la notification de Department B", aGroups.Count == 0);
            t.Check("Rien ne révèle l'existence de la demande à Department A (unread = 0)", aGroups.Sum(g => g.UnreadCount) == 0);
            t.Check("Contrôle : Department B reçoit bien sa notification", Read(ctx, "P04-B").SelectMany(g => g.Notifications).Any());
        }

        // Scenario: Aucun contenu sensible ni incitation à sortir de l'outil (C2).
        {
            var ctx = new NotificationTestContext();
            ctx.EmitScope("sens-B", "ContributionSubmitted", "M2", "Mission Beta", "BC-03", "DeptB",
                ConfidentialityLevel.Confidential).GetAwaiter().GetResult();
            var view = Read(ctx, "P04-B").SelectMany(g => g.Notifications).Single();
            var payload = $"{view.TypeCode}|{view.MissionLabel}";
            t.Check("Le libellé ne contient pas le contenu C2", view.MissionLabel == "Mission Beta");
            t.Check("Le libellé n'invite pas à sortir de la plateforme (pas de lien externe)",
                !payload.Contains("http", StringComparison.OrdinalIgnoreCase) && !payload.Contains('@'));
        }

        // Scenario: État Vide - aucune notification.
        {
            var ctx = new NotificationTestContext();
            t.Check("Aucune notification → centre vide", Read(ctx, "P04-A").Count == 0);
        }

        // Scenario: Idempotence (exactly-once) — un événement BC-03 rejoué ne crée pas de doublon.
        {
            var ctx = new NotificationTestContext();
            var first = ctx.EmitScope("dup-1", "InputRequestReceived", "M1", "Mission Alpha", "BC-03", "DeptA").GetAwaiter().GetResult();
            var second = ctx.EmitScope("dup-1", "InputRequestReceived", "M1", "Mission Alpha", "BC-03", "DeptA").GetAwaiter().GetResult();
            t.Check("Première émission : Appended", first == NotificationAppendResult.Appended);
            t.Check("Rejeu de la même clé : AlreadyNotified (anti-doublon)", second == NotificationAppendResult.AlreadyNotified);
            t.Check("Une seule notification persistée malgré le rejeu",
                Read(ctx, "P04-A").SelectMany(g => g.Notifications).Count() == 1);
        }
    }

    private static IReadOnlyList<MissionNotificationGroupView> Read(NotificationTestContext ctx, string profileId)
    {
        var profile = ctx.Profile(profileId);
        return ctx.Reader.ReadAsync(profile, new NotificationQuery()).GetAwaiter().GetResult();
    }
}
