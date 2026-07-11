using Edatadoc.Access.Domain;
using EDataDoc.Modules.Knowledge.Application;
using EDataDoc.Modules.Knowledge.Domain;

namespace EDataDoc.Modules.Knowledge.Tests.Tests;

/// <summary>US-070 — Capturer les décisions et outcomes post-mission.</summary>
public static class Us070DecisionCaptureTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-070 — Capturer les décisions et outcomes post-mission");

        // Scenario: Capturer une décision structurée (P03 autorisé).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.MissionAccess.Authorize(p03.ProfileId, "M-2026-014");

            var result = ctx.Module.Decisions.Capture(p03, new CaptureDecisionCommand
            {
                MissionId = "M-2026-014", Type = "Decision", Description = "Poursuivre le partenariat"
            });

            t.Check("Decision Record enregistré", result.Success);
            t.Check("Auteur tracé (R-DEC-01)", result.Value!.CapturedBy == p03.ProfileId);
            t.Check("Date de capture tracée (R-DEC-01)", result.Value!.CapturedAt == ctx.Clock.UtcNow);
            t.Check("Capture journalisée (BC-10)", ctx.Audit.Has("OutcomeCaptured", "Recorded"));
        }

        // Scenario: Capturer un follow-up avec owner et dueDate (P05 autorisé).
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            ctx.MissionAccess.Authorize(p05.ProfileId, "M-2026-014");

            var result = ctx.Module.Decisions.Capture(p05, new CaptureDecisionCommand
            {
                MissionId = "M-2026-014", Type = "FollowUpAction",
                Description = "Envoyer le compte rendu", Owner = "Cabinet", DueDate = ctx.Clock.UtcNow.AddDays(7)
            });

            t.Check("Follow-up enregistré avec owner", result.Success && result.Value!.Owner == "Cabinet");
            t.Check("dueDate enregistrée", result.Value!.DueDate == ctx.Clock.UtcNow.AddDays(7));
            t.Check("Type = FollowUpAction", result.Value!.Type == DecisionType.FollowUpAction);
        }

        // Scenario: Type invalide rejeté (abuse).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.MissionAccess.Authorize(p03.ProfileId, "M-2026-014");

            var result = ctx.Module.Decisions.Capture(p03, new CaptureDecisionCommand
            {
                MissionId = "M-2026-014", Type = "Rumor", Description = "..."
            });

            t.Check("Type hors énumération rejeté", result.Failure == FailureKind.Validation && result.Field == "type");
            t.Check("Aucun OutcomeCaptured journalisé", !ctx.Audit.Has("OutcomeCaptured", "Recorded"));
            t.Check("Tentative journalisée (InvalidDecisionType)", ctx.Audit.HasSecurityEvent("InvalidDecisionType"));
            var list = ctx.Module.Decisions.ListForMission(p03, "M-2026-014");
            t.Check("Aucun enregistrement créé", list.Success && list.Value!.Count == 0);
        }

        // Scenario: Description vide rejetée (validation).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.MissionAccess.Authorize(p03.ProfileId, "M-2026-014");

            var result = ctx.Module.Decisions.Capture(p03, new CaptureDecisionCommand
            {
                MissionId = "M-2026-014", Type = "Commitment", Description = "   "
            });

            t.Check("Description obligatoire rejetée", result.Failure == FailureKind.Validation && result.Field == "description");
        }

        // Scenario: Capture non autorisée sur la mission (abuse).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG); // rôle habilité mais NON autorisé sur la mission
            var result = ctx.Module.Decisions.Capture(p03, new CaptureDecisionCommand
            {
                MissionId = "M-2026-014", Type = "Decision", Description = "..."
            });

            t.Check("Refus serveur (non autorisé sur la mission)", result.Failure == FailureKind.Forbidden);
            t.Check("Refus journalisé (MissionAccessDenied)", ctx.Audit.HasSecurityEvent("MissionAccessDenied"));
        }

        // Scenario: Rôle non habilité (P04) refusé.
        {
            var ctx = new TestContext();
            var p04 = TestContext.Profile(Role.P04_DEPT);
            ctx.MissionAccess.Authorize(p04.ProfileId, "M-2026-014");

            var result = ctx.Module.Decisions.Capture(p04, new CaptureDecisionCommand
            {
                MissionId = "M-2026-014", Type = "Decision", Description = "..."
            });

            t.Check("Rôle non habilité → refus serveur", result.Failure == FailureKind.Forbidden);
            t.Check("Tentative journalisée (UnauthorizedCapture)", ctx.Audit.HasSecurityEvent("UnauthorizedCapture"));
        }

        // Scenario: État Vide (aucune décision capturée).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.MissionAccess.Authorize(p03.ProfileId, "M-2026-014");

            var list = ctx.Module.Decisions.ListForMission(p03, "M-2026-014");
            t.Check("État Vide exposé (liste vide)", list.Success && list.Value!.Count == 0);
        }

        // Scenario: État Erreur avec reprise (sauvegarde indisponible).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.MissionAccess.Authorize(p03.ProfileId, "M-2026-014");
            ctx.DecisionStore.SimulateUnavailable = true;

            var result = ctx.Module.Decisions.Capture(p03, new CaptureDecisionCommand
            {
                MissionId = "M-2026-014", Type = "Decision", Description = "Sera perdue ? Non — reprise possible"
            });

            t.Check("Sauvegarde indisponible → état Erreur (reprise)", result.Failure == FailureKind.Unavailable);
        }
    }
}
