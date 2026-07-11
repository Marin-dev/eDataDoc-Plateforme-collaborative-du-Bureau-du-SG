using Edatadoc.Access.Domain;
using EDataDoc.Modules.Mission.Application;
using EDataDoc.Modules.Mission.Domain;

namespace EDataDoc.Modules.Mission.Tests.Tests;

/// <summary>US-062 — Comportement dégradé acceptable en connexion instable (reprise revérifiée serveur).</summary>
public static class Us062DegradedTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-062 — Comportement dégradé en connexion instable");

        // Scenario: Reprise à la reconnexion — l'autorisation est revérifiée côté serveur avant réaffichage.
        {
            var ctx = new TestContext();
            var p01 = TestContext.Profile(Role.P01_SGL);
            ctx.SeedWorkspace("M-2026-050", "ENG-50", ConfidentialityLevel.Confidential, MissionLifecycleStatus.Delivered,
                withPackage: true, finalDocs: new[] { "FD-50" });
            ctx.AccessPolicy.Authorize(p01.ProfileId, "M-2026-050");

            var revalidate = ctx.Module.Consultation.RevalidateAccess(p01, "M-2026-050");
            t.Check("Reprise autorisée → réaffichage permis (autorisation revérifiée)", revalidate.Success);
        }

        // Scenario: Pas d'extraction de contenu sensible hors ligne (abuse) — reprise repasse par le contrôle serveur.
        {
            var ctx = new TestContext();
            var p01 = TestContext.Profile(Role.P01_SGL);
            ctx.SeedWorkspace("M-2026-051", "ENG-51", ConfidentialityLevel.HighlyConfidential, MissionLifecycleStatus.Delivered,
                withPackage: true, finalDocs: new[] { "FD-51" });
            // P01 non autorisé sur cette mission C3.

            var revalidate = ctx.Module.Consultation.RevalidateAccess(p01, "M-2026-051");
            t.Check("Mission C3 non autorisée → reprise refusée (aucun contenu servi)", revalidate.Failure == FailureKind.NotFound);

            // Même en tentant d'ouvrir directement le document, le serveur refuse (aucun cache non protégé exploitable).
            var open = ctx.Module.Consultation.OpenFinalDocument(p01, "M-2026-051", "FD-51");
            t.Check("Ouverture directe également refusée (non-divulgation)", open.Failure == FailureKind.NotFound);
        }

        // Scenario: État Erreur distinct de l'état Offline — le serveur répond en erreur (indisponibilité).
        {
            var ctx = new TestContext();
            var p01 = TestContext.Profile(Role.P01_SGL);
            ctx.SeedWorkspace("M-2026-052", "ENG-52", ConfidentialityLevel.Confidential, MissionLifecycleStatus.Delivered,
                withPackage: true, finalDocs: new[] { "FD-52" });
            ctx.AccessPolicy.Authorize(p01.ProfileId, "M-2026-052");
            ctx.Store.SimulateReadUnavailable = true;

            var revalidate = ctx.Module.Consultation.RevalidateAccess(p01, "M-2026-052");
            t.Check("Erreur serveur → Unavailable (distinct d'un état Offline réseau côté client)",
                revalidate.Failure == FailureKind.Unavailable);
        }

        // Scenario: Reprise sur mission qui n'est plus livrée → aucun contenu re-servi.
        {
            var ctx = new TestContext();
            var p01 = TestContext.Profile(Role.P01_SGL);
            ctx.SeedWorkspace("M-2026-053", "ENG-53", ConfidentialityLevel.Confidential, MissionLifecycleStatus.AwaitingSignOff,
                withPackage: true, finalDocs: new[] { "FD-53" });
            ctx.AccessPolicy.Authorize(p01.ProfileId, "M-2026-053");

            var revalidate = ctx.Module.Consultation.RevalidateAccess(p01, "M-2026-053");
            t.Check("Mission non livrée → reprise ne re-sert aucun contenu", revalidate.Failure == FailureKind.NotFound);
        }
    }
}
