using EDataDoc.Modules.Notifications.Application;
using EDataDoc.Modules.Notifications.Application.Ports;
using EDataDoc.Modules.Notifications.Domain;
using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Notifications.Tests.Tests;

/// <summary>L1 — invariants du domaine BC-09 (validation d'entrée, R-NOT-01 structurel, idempotence).</summary>
public static class NotificationDomainTests
{
    public static void Run(TestRunner t)
    {
        t.Section("L1 — Domaine Notification (validation, R-NOT-01, idempotence)");

        // Type : catalogue fermé — code inconnu rejeté (validation des entrées, US-037).
        t.Throws<NotificationValidationException>(
            "Type de notification inconnu rejeté",
            () => NotificationType.FromCode("SomethingArbitrary"));
        t.Check("Type valide accepté", NotificationType.FromCode("InputRequestReceived") == NotificationType.InputRequestReceived);

        // MissionReference : MissionId obligatoire (clé de regroupement RUX6).
        t.Throws<NotificationValidationException>(
            "Référence de mission vide rejetée",
            () => MissionReference.Create("  ", "Mission X"));

        // MissionReference : libellé borné (garde-fou anti-fuite R-NOT-01).
        t.Throws<NotificationValidationException>(
            "Libellé de mission surdimensionné rejeté (R-NOT-01)",
            () => MissionReference.Create("M1", new string('x', MissionReference.MaxLabelLength + 1)));

        // NotificationTarget : BC émetteur obligatoire.
        t.Throws<NotificationValidationException>(
            "Bounded Context émetteur vide rejeté",
            () => NotificationTarget.Create("", Department.Of("DeptA"), ConfidentialityLevel.PublicInternal));

        // Notification.Create : clé d'idempotence obligatoire (exactly-once).
        t.Throws<NotificationValidationException>(
            "Clé d'idempotence vide rejetée",
            () => Notification.Create(
                Guid.NewGuid(), "  ", NotificationType.ContributionSubmitted,
                MissionReference.Create("M1", "Mission 1"),
                NotificationTarget.Create("BC-03", Department.Of("DeptA"), ConfidentialityLevel.PublicInternal),
                recipientProfileId: null,
                occurredAt: DateTimeOffset.UnixEpoch, createdAt: DateTimeOffset.UnixEpoch));

        // R-NOT-01 structurel : aucune API pour attacher du contenu — la vue n'expose que des métadonnées.
        {
            var n = Notification.Create(
                Guid.NewGuid(), "k-struct", NotificationType.ApprovalGranted,
                MissionReference.Create("M1", "Mission 1"),
                NotificationTarget.Create("BC-05", Department.Of("DeptA"), ConfidentialityLevel.HighlyConfidential),
                recipientProfileId: "P02",
                occurredAt: DateTimeOffset.UnixEpoch, createdAt: DateTimeOffset.UnixEpoch);
            var view = NotificationView.From(n);
            var props = typeof(NotificationView).GetProperties().Select(p => p.Name).ToHashSet();
            var allowed = new HashSet<string> { "NotificationId", "TypeCode", "MissionId", "MissionLabel", "OccurredAt", "CreatedAt", "IsRead" };
            t.Check("La vue n'expose QUE des métadonnées (aucun champ de contenu/URL/e-mail — R-NOT-01/SEC-REQ-25)",
                props.SetEquals(allowed));
            t.Check("Aucun contenu C3 dans la vue même pour une cible C3 (seul le type est exposé)",
                view.TypeCode == "ApprovalGranted");
        }

        // MarkRead : idempotent — conserve le premier accusé de lecture.
        {
            var n = Notification.Create(
                Guid.NewGuid(), "k-read", NotificationType.ContributionSubmitted,
                MissionReference.Create("M1", "Mission 1"),
                NotificationTarget.Create("BC-03", null, ConfidentialityLevel.PublicInternal),
                recipientProfileId: null,
                occurredAt: DateTimeOffset.UnixEpoch, createdAt: DateTimeOffset.UnixEpoch);
            var first = new DateTimeOffset(2026, 7, 2, 10, 0, 0, TimeSpan.Zero);
            var second = new DateTimeOffset(2026, 7, 2, 11, 0, 0, TimeSpan.Zero);
            n.MarkRead(first);
            n.MarkRead(second);
            t.Check("MarkRead pose l'état lu", n.IsRead);
            t.Check("MarkRead idempotent (garde le premier horodatage)", n.ReadAt == first);
        }

        // Emitter : horodatage serveur imposé (CreatedAt = horloge serveur).
        {
            var ctx = new NotificationTestContext();
            ctx.Clock.UtcNow = new DateTimeOffset(2026, 7, 2, 12, 0, 0, TimeSpan.Zero);
            ctx.EmitScope("k-clock", "InputRequestReceived", "M9", "Mission 9", "BC-03", "DeptA").GetAwaiter().GetResult();
            var p04a = ctx.Profile("P04-A");
            var groups = ctx.Reader.ReadAsync(p04a, new NotificationQuery()).GetAwaiter().GetResult();
            var view = groups.SelectMany(g => g.Notifications).Single();
            t.Check("CreatedAt provient de l'horloge serveur (non falsifiable client)",
                view.CreatedAt == ctx.Clock.UtcNow);
        }
    }
}
