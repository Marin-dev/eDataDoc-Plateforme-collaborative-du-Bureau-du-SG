using Edatadoc.Access.Domain;
using EDataDoc.Modules.Planning.Application;
using EDataDoc.Modules.Planning.Domain;

namespace EDataDoc.Modules.Planning.Tests.Tests;

/// <summary>US-012 — Tracer la décision d'engagement (Approve / Decline).</summary>
public static class Us012DecisionTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-012 — Tracer la décision d'engagement (Approve / Decline)");

        // Scenario: Décision nominale Approve par un P02 habilité.
        {
            var ctx = new TestContext();
            var p02 = TestContext.Profile(Role.P02_SGM);
            var eng = ctx.Seed("Réunion bilatérale", ConfidentialityLevel.PublicInternal);

            var result = ctx.Module.Decisions.Decide(p02, new RecordEngagementDecisionCommand
            {
                EngagementId = eng.Id.Value,
                Action = DecisionAction.Approve,
                Rationale = "Priorité stratégique",
            });

            t.Check("Décision Approve acceptée", result.Success);
            t.Check("Engagement passe à Approved", result.Value!.Status == DecisionStatus.Approved);
            t.Check("Auteur = profil serveur", result.Value!.DecidedByProfileId == p02.ProfileId);
            t.Check("Horodatage serveur retenu (SEC-REQ-17)", result.Value!.DecidedAtUtc == ctx.Clock.UtcNow);
            t.Check("Décision journalisée (SEC-REQ-15)", ctx.Audit.Has("EngagementDecisionRecorded", "Recorded"));

            // R-ENG-04 : provisioning aval autorisé une fois Approved.
            ctx.Store.TryGet(eng.Id, out var persisted);
            t.Check("Provisioning aval autorisé après Approve (R-ENG-04)", persisted.IsWorkspaceProvisioningAllowed);
        }

        // Scenario: Décision Decline avec justification obligatoire.
        {
            var ctx = new TestContext();
            var p02 = TestContext.Profile(Role.P02_SGM);
            var eng = ctx.Seed("Événement protocole", ConfidentialityLevel.PublicInternal);

            var result = ctx.Module.Decisions.Decide(p02, new RecordEngagementDecisionCommand
            {
                EngagementId = eng.Id.Value,
                Action = DecisionAction.Decline,
                Rationale = null,
            });

            t.Check("Decline sans motif → refusé", !result.Success);
            t.Check("Erreur de champ sur la justification (rationale)", result.Field == "rationale");

            ctx.Store.TryGet(eng.Id, out var persisted);
            t.Check("État reste Pending après refus de validation", persisted.Decision.IsPending);
        }

        // Scenario: Abuse - un rôle non habilité tente de décider (SEC-REQ-05).
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            var eng = ctx.Seed("Visite haut niveau", ConfidentialityLevel.PublicInternal);

            var result = ctx.Module.Decisions.Decide(p05, new RecordEngagementDecisionCommand
            {
                EngagementId = eng.Id.Value,
                Action = DecisionAction.Approve,
                Rationale = "tentative",
            });

            t.Check("Rôle non-P02 → décision refusée serveur", result.Failure == FailureKind.Forbidden);
            t.Check("Tentative journalisée comme événement de sécurité",
                ctx.Audit.HasSecurityEvent("UnauthorizedDecision"));

            ctx.Store.TryGet(eng.Id, out var persisted);
            t.Check("L'état de l'engagement reste Pending", persisted.Decision.IsPending);
        }

        // Scenario: Immutabilité - une décision terminale n'est pas réécrite silencieusement.
        {
            var ctx = new TestContext();
            var p02 = TestContext.Profile(Role.P02_SGM);
            var eng = ctx.Seed("Sommet", ConfidentialityLevel.PublicInternal);

            ctx.Module.Decisions.Decide(p02, new RecordEngagementDecisionCommand
            { EngagementId = eng.Id.Value, Action = DecisionAction.Approve, Rationale = "ok" });

            var second = ctx.Module.Decisions.Decide(p02, new RecordEngagementDecisionCommand
            { EngagementId = eng.Id.Value, Action = DecisionAction.Decline, Rationale = "changement" });

            t.Check("Redécider une décision terminale → refusé (immutabilité)", !second.Success);
            ctx.Store.TryGet(eng.Id, out var persisted);
            t.Check("La décision d'origine (Approved) est conservée", persisted.Decision.Status == DecisionStatus.Approved);
        }

        // Scenario: État Erreur à l'enregistrement - l'état n'est pas modifié.
        {
            var ctx = new TestContext();
            var p02 = TestContext.Profile(Role.P02_SGM);
            var eng = ctx.Seed("Réunion", ConfidentialityLevel.PublicInternal);

            ctx.Store.SimulateUnavailable = true;
            var result = ctx.Module.Decisions.Decide(p02, new RecordEngagementDecisionCommand
            { EngagementId = eng.Id.Value, Action = DecisionAction.Approve, Rationale = "ok" });

            t.Check("Service indisponible → état Erreur", result.Failure == FailureKind.Unavailable);

            ctx.Store.SimulateUnavailable = false;
            ctx.Store.TryGet(eng.Id, out var persisted);
            t.Check("L'état de l'engagement n'est pas modifié (reste Pending)", persisted.Decision.IsPending);
        }
    }
}
