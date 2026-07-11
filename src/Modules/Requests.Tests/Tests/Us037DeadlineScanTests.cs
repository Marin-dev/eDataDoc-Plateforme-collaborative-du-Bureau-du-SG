using Edatadoc.Access.Domain;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.Requests.Domain;

namespace EDataDoc.Modules.Requests.Tests.Tests;

/// <summary>
/// US-037 (R-AUDIT-09) — Déclencheur d'échéance approchante. Preuve L2 du service testé
/// <see cref="DeadlineScanService"/> : détection de la fenêtre d'approche (SendBy - N jours), émission
/// vers le port BC-09, exclusion des Drafts soumis / non approchants, et idempotence « une seule fois
/// par draft/fenêtre » (clé déterministe → dédoublonnage par l'émetteur BC-09).
/// </summary>
public static class Us037DeadlineScanTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-037 — Déclencheur d'échéance approchante (RequestDeadlineApproaching)");

        // Scenario: Une échéance dans la fenêtre d'approche → notification émise, cloisonnée à la Department.
        {
            var ctx = new TestContext();
            // Échéance dans 1 jour (fenêtre d'approche = 2 jours) → approchante.
            ctx.CreateRequest(TestContext.DataDoc(), ctx.Clock.UtcNow.AddDays(1), ConfidentialityLevel.PublicInternal, "DEPT-A");

            var emitted = ctx.Module.Deadlines.ScanAndNotify();
            t.Check("Une émission d'échéance approchante", emitted == 1);
            t.Check("Type = RequestDeadlineApproaching",
                ctx.NotificationPort.CountOf("RequestDeadlineApproaching") == 1);
            var note = ctx.NotificationPort.Emitted.Single(n => n.TypeCode == "RequestDeadlineApproaching");
            t.Check("Notification cloisonnée à la Department (aucun destinataire nominal)",
                note.OwnerDepartment?.Code == "DEPT-A" && note.RecipientProfileId is null);
            t.Check("Balayage journalisé", ctx.Audit.Has("RequestDeadlineApproachingScanned", "Recorded"));
        }

        // Scenario: Échéance encore lointaine (hors fenêtre) → aucune émission.
        {
            var ctx = new TestContext();
            ctx.CreateRequest(TestContext.DataDoc(), ctx.Clock.UtcNow.AddDays(10), ConfidentialityLevel.PublicInternal, "DEPT-A");
            var emitted = ctx.Module.Deadlines.ScanAndNotify();
            t.Check("Échéance lointaine → aucune notification", emitted == 0);
        }

        // Scenario: Échéance déjà dépassée (Overdue) → pas « approchante », aucune émission ici.
        {
            var ctx = new TestContext();
            ctx.CreateRequest(TestContext.DataDoc(), ctx.Clock.UtcNow.AddDays(1), ConfidentialityLevel.PublicInternal, "DEPT-A");
            ctx.Clock.UtcNow = ctx.Clock.UtcNow.AddDays(3); // dépasse l'échéance
            var emitted = ctx.Module.Deadlines.ScanAndNotify();
            t.Check("Échéance dépassée (Overdue) → aucune notification d'approche", emitted == 0);
        }

        // Scenario: Draft déjà soumis → aucune notification d'échéance approchante.
        {
            var ctx = new TestContext();
            var created = ctx.CreateRequest(TestContext.DataDoc(), ctx.Clock.UtcNow.AddDays(1), ConfidentialityLevel.PublicInternal, "DEPT-A");
            var draftId = created.Value!.DraftFor(Department.Of("DEPT-A"))!.Id.Value;
            ctx.Module.Contribution.Submit(TestContext.Contributor("DEPT-A"),
                new SubmitContributionCommand { DraftId = draftId, InlineContent = "contenu" });

            var emitted = ctx.Module.Deadlines.ScanAndNotify();
            t.Check("Draft soumis → aucune notification d'approche", emitted == 0);
        }

        // Scenario (idempotence) : deux balayages successifs → MÊME clé (une seule fois par draft/fenêtre).
        {
            var ctx = new TestContext();
            ctx.CreateRequest(TestContext.DataDoc(), ctx.Clock.UtcNow.AddDays(1), ConfidentialityLevel.PublicInternal, "DEPT-A");

            ctx.Module.Deadlines.ScanAndNotify();
            ctx.Module.Deadlines.ScanAndNotify();
            var keys = ctx.NotificationPort.Emitted
                .Where(n => n.TypeCode == "RequestDeadlineApproaching")
                .Select(n => n.IdempotencyKey)
                .Distinct()
                .ToList();
            t.Check("Clé d'idempotence STABLE entre deux balayages (dédup BC-09 → une seule fois)", keys.Count == 1);
        }

        // Scenario: Chaque Department ciblée non soumise reçoit sa propre notification d'approche.
        {
            var ctx = new TestContext();
            ctx.CreateRequest(TestContext.DataDoc(), ctx.Clock.UtcNow.AddDays(1), ConfidentialityLevel.PublicInternal, "DEPT-A", "DEPT-B");
            var emitted = ctx.Module.Deadlines.ScanAndNotify();
            t.Check("Deux Departments Pending approchantes → deux émissions", emitted == 2);
        }

        // Scenario: Store de lecture indisponible → best-effort, aucune émission, aucune exception.
        {
            var ctx = new TestContext();
            ctx.CreateRequest(TestContext.DataDoc(), ctx.Clock.UtcNow.AddDays(1), ConfidentialityLevel.PublicInternal, "DEPT-A");
            ctx.RequestStore.SimulateReadUnavailable = true;
            var emitted = ctx.Module.Deadlines.ScanAndNotify();
            t.Check("Store indisponible → 0 émission (best-effort, pas d'échec propagé)", emitted == 0);
        }
    }
}
