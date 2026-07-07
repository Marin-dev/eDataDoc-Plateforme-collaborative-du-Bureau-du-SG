using Edatadoc.Access.Domain;
using EDataDoc.Modules.Knowledge.Application;
using EDataDoc.Modules.Knowledge.Domain;

namespace EDataDoc.Modules.Knowledge.Tests.Tests;

/// <summary>US-082 — Réutiliser un contenu antérieur dans une nouvelle mission [INTÉGRATION inter-BC : BC-02].</summary>
public static class Us082ReuseTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-082 — Réutiliser un contenu antérieur");

        // Scenario: Réutilisation nominale d'un contenu autorisé (Mission Report publié).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            var p07 = TestContext.Profile(Role.P07_Admin);
            ctx.SeedEnrichedReport("R-1", "M-1");
            ctx.Module.Reports.Publish(p07, "R-1");
            ctx.SeedReportEntry("KCE-1", "Rapport antérieur", "R-1", "M-1");
            ctx.ReuseGateway.MakeEditable(p03.ProfileId, "M-NEW");

            var result = ctx.Module.Reuse.Reuse(p03, new ReuseContentCommand { EntryId = "KCE-1", TargetMissionId = "M-NEW" });

            t.Check("Contenu réutilisé dans la nouvelle mission", result.Success);
            t.Check("Lien vers la Knowledge Centre Entry source enregistré (BC-02)", ctx.ReuseGateway.Attached.Any(a => a.Target == "M-NEW" && a.Entry == "KCE-1"));
            t.Check("Compteur de réutilisation incrémenté (KPI K8)", result.Value!.NewReuseCount == 1);
            t.Check("Réutilisation journalisée", ctx.Audit.Has("ContentReused", "Recorded"));
        }

        // Scenario: Réutilisation hors droits refusée (abuse) — Department non habilité.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG); // non habilité Finance/confidentiel
            ctx.SeedEntry("KCE-FIN", KnowledgeCategory.KeyCorporateDocument, "Budget", ConfidentialityLevel.Confidential, department: "Finance");
            ctx.ReuseGateway.MakeEditable(p03.ProfileId, "M-NEW");

            var result = ctx.Module.Reuse.Reuse(p03, new ReuseContentCommand { EntryId = "KCE-FIN", TargetMissionId = "M-NEW" });

            t.Check("Réutilisation hors droits refusée", result.Failure == FailureKind.Forbidden);
            t.Check("Tentative journalisée (ReuseAccessDenied)", ctx.Audit.HasSecurityEvent("ReuseAccessDenied"));
            ctx.Catalog.TryGet(EntryId.Of("KCE-FIN"), out var entry);
            t.Check("Compteur NON incrémenté", entry.ReuseCount == 0);
            t.Check("Aucun rattachement effectué", ctx.ReuseGateway.Attached.Count == 0);
        }

        // Scenario: Rôle non P03 refusé.
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            ctx.SeedEntry("KCE-T", KnowledgeCategory.Template, "Template");
            ctx.ReuseGateway.MakeEditable(p05.ProfileId, "M-NEW");

            var result = ctx.Module.Reuse.Reuse(p05, new ReuseContentCommand { EntryId = "KCE-T", TargetMissionId = "M-NEW" });
            t.Check("Rôle non habilité → refus serveur", result.Failure == FailureKind.Forbidden);
            t.Check("Refus journalisé (UnauthorizedReuse)", ctx.Audit.HasSecurityEvent("UnauthorizedReuse"));
        }

        // Scenario: Mission cible non éditable → refus.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.SeedEntry("KCE-T", KnowledgeCategory.Template, "Template");
            // La mission cible n'est PAS déclarée éditable.

            var result = ctx.Module.Reuse.Reuse(p03, new ReuseContentCommand { EntryId = "KCE-T", TargetMissionId = "M-NEW" });
            t.Check("Mission cible non éditable → refus", result.Failure == FailureKind.Forbidden);
            t.Check("Refus journalisé (TargetNotEditable)", ctx.Audit.HasSecurityEvent("TargetNotEditable"));
        }

        // Scenario: État Vide — aucun contenu réutilisable pour l'Access Profile.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.SeedEntry("KCE-C", KnowledgeCategory.Reference, "Doc confidentiel", ConfidentialityLevel.Confidential);

            var listing = ctx.Module.KnowledgeCentre.Browse(p03);
            t.Check("Aucun contenu réutilisable → état Vide (sortie)", listing.Success && listing.Value!.IsEmpty);
        }

        // Scenario (F5) : sélecteur de mission cible — le service ne liste QUE les missions éditables du profil.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.ReuseGateway.MakeEditable(p03.ProfileId, "M-NEW");
            ctx.ReuseGateway.MakeEditable(p03.ProfileId, "M-OTHER");

            var result = ctx.Module.Reuse.ListEditableTargets(p03);

            t.Check("Liste des missions éditables retournée", result.Success);
            t.Check("Les deux missions éditables du profil sont proposées", result.Value!.Count == 2
                && result.Value!.Any(m => m.MissionId == "M-NEW")
                && result.Value!.Any(m => m.MissionId == "M-OTHER"));
        }

        // Scenario (F5) : rôle non habilité au réemploi → sélecteur VIDE (aucune fuite, pas de 403 à gérer côté UI).
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            ctx.ReuseGateway.MakeEditable(p05.ProfileId, "M-NEW");

            var result = ctx.Module.Reuse.ListEditableTargets(p05);

            t.Check("Rôle non P03 → aucune mission cible proposée", result.Success && result.Value!.Count == 0);
        }

        // Scenario: État Erreur avec retry — service de réutilisation indisponible, aucune réutilisation partielle.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.SeedEntry("KCE-T", KnowledgeCategory.Template, "Template");
            ctx.ReuseGateway.MakeEditable(p03.ProfileId, "M-NEW");
            ctx.ReuseGateway.SimulateAttachFailure = true;

            var result = ctx.Module.Reuse.Reuse(p03, new ReuseContentCommand { EntryId = "KCE-T", TargetMissionId = "M-NEW" });
            t.Check("Service indisponible → état Erreur", result.Failure == FailureKind.Unavailable);
            ctx.Catalog.TryGet(EntryId.Of("KCE-T"), out var entry);
            t.Check("Aucune réutilisation partielle (compteur inchangé)", entry.ReuseCount == 0);
        }
    }
}
