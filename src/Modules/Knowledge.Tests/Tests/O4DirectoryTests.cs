using Edatadoc.Access.Domain;
using EDataDoc.Modules.Knowledge.Application;
using EDataDoc.Modules.Knowledge.Domain;

namespace EDataDoc.Modules.Knowledge.Tests.Tests;

/// <summary>O4 — Annuaires : répertoires Contacts / Hôtels cloisonnés (lecture) + gestion réservée (P05/P07, garde serveur).</summary>
public static class O4DirectoryTests
{
    public static void Run(TestRunner t)
    {
        t.Section("O4 — Annuaires (Contacts / Hôtels)");

        // Scenario: Répertoire Contacts nominal — seul le type demandé est renvoyé.
        {
            var ctx = new TestContext();
            var reader = TestContext.Profile(Role.P04_DEPT);
            ctx.SeedContact("DIR-C-1", "Marie Laurent");
            ctx.SeedContact("DIR-C-2", "Jonas Weber");
            ctx.SeedHotel("DIR-H-1", "Hôtel Concorde");

            var result = ctx.Module.Directory.ListDirectory(reader, new DirectoryQuery { Kind = DirectoryEntryKind.Contact });

            t.Check("Répertoire chargé", result.Success);
            t.Check("Seuls les Contacts sont renvoyés (pas les Hôtels)", result.Value!.Entries.Count == 2
                && result.Value!.Entries.All(e => e.Kind == DirectoryEntryKind.Contact));
        }

        // Scenario: Répertoire Hôtels — bascule de type.
        {
            var ctx = new TestContext();
            var reader = TestContext.Profile(Role.P04_DEPT);
            ctx.SeedContact("DIR-C-1", "Marie Laurent");
            ctx.SeedHotel("DIR-H-1", "Hôtel Concorde");

            var result = ctx.Module.Directory.ListDirectory(reader, new DirectoryQuery { Kind = DirectoryEntryKind.Hotel });
            t.Check("Seuls les Hôtels sont renvoyés", result.Success && result.Value!.Entries.Count == 1
                && result.Value!.Entries[0].Kind == DirectoryEntryKind.Hotel);
        }

        // Scenario: Filtre léger (non-IA) — appliqué côté données autorisées.
        {
            var ctx = new TestContext();
            var reader = TestContext.Profile(Role.P04_DEPT);
            ctx.SeedContact("DIR-C-1", "Marie Laurent");
            ctx.SeedContact("DIR-C-2", "Jonas Weber");

            var result = ctx.Module.Directory.ListDirectory(reader,
                new DirectoryQuery { Kind = DirectoryEntryKind.Contact, Filter = "weber" });
            t.Check("Filtre insensible à la casse", result.Success && result.Value!.Entries.Count == 1
                && result.Value!.Entries[0].Name == "Jonas Weber");
        }

        // Scenario: État Vide → sortie côté UI (aucun contact dans le périmètre).
        {
            var ctx = new TestContext();
            var reader = TestContext.Profile(Role.P04_DEPT);
            var result = ctx.Module.Directory.ListDirectory(reader, new DirectoryQuery { Kind = DirectoryEntryKind.Contact });
            t.Check("Répertoire vide → état Vide", result.Success && result.Value!.IsEmpty);
        }

        // Scenario: Cloisonnement (R-ACC-04) — contact Finance C3 non rendu pour un profil non habilité.
        {
            var ctx = new TestContext();
            var reader = TestContext.Profile(Role.P03_DSG); // pivot NON habilité C3 Finance
            ctx.SeedContact("DIR-C-PUB", "Contact public");
            ctx.SeedContact("DIR-C-FIN", "Référente budgétaire", ConfidentialityLevel.HighlyConfidential, department: "Finance");

            var result = ctx.Module.Directory.ListDirectory(reader, new DirectoryQuery { Kind = DirectoryEntryKind.Contact });
            t.Check("Contact Finance C3 non rendu (cloisonnement)", result.Success
                && result.Value!.Entries.Count == 1
                && result.Value!.Entries.All(e => e.EntryId != "DIR-C-FIN"));
        }

        // Scenario: Habilitation C3 → le contact Finance devient visible.
        {
            var ctx = new TestContext();
            var cleared = TestContext.Profile(Role.P06_MissionHRFinance);
            ctx.KnowledgeAccess.ClearConfidential(cleared.ProfileId);
            ctx.KnowledgeAccess.ClearDepartment(cleared.ProfileId, "Finance");
            ctx.SeedContact("DIR-C-FIN", "Référente budgétaire", ConfidentialityLevel.HighlyConfidential, department: "Finance");

            var result = ctx.Module.Directory.ListDirectory(cleared, new DirectoryQuery { Kind = DirectoryEntryKind.Contact });
            t.Check("Profil habilité voit le contact Finance C3", result.Success && result.Value!.Entries.Count == 1);
        }

        // Scenario: Gestion nominale (P05) — ajout d'un contact, tracé BC-10.
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);

            var result = ctx.Module.Directory.Upsert(p05, new UpsertDirectoryEntryCommand
            {
                Kind = DirectoryEntryKind.Contact,
                Name = "Nouveau contact",
                Organization = "Bureau du SG",
                Email = "n.contact@example.org",
            });

            t.Check("Contact ajouté (P05)", result.Success && result.Value!.Kind == DirectoryEntryKind.Contact);
            t.Check("Ajout journalisé (BC-10)", ctx.Audit.Has("DirectoryEntryAdded", "Recorded"));
            t.Check("Entrée présente dans le répertoire", ctx.Module.Directory
                .ListDirectory(p05, new DirectoryQuery { Kind = DirectoryEntryKind.Contact }).Value!.Entries.Count == 1);
        }

        // Scenario: Gestion P07 (Admin DataDoc) — ajout d'un hôtel autorisé.
        {
            var ctx = new TestContext();
            var p07 = TestContext.Profile(Role.P07_Admin);
            var result = ctx.Module.Directory.Upsert(p07, new UpsertDirectoryEntryCommand
            {
                Kind = DirectoryEntryKind.Hotel,
                Name = "Hôtel de référence",
                City = "Paris",
                Country = "France",
            });
            t.Check("P07 peut gérer l'annuaire", result.Success);
        }

        // Scenario: Mise à jour d'une entrée existante (EntryId fourni) — tracée « Updated ».
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            ctx.SeedContact("DIR-C-1", "Ancien nom");

            var result = ctx.Module.Directory.Upsert(p05, new UpsertDirectoryEntryCommand
            {
                EntryId = "DIR-C-1",
                Kind = DirectoryEntryKind.Contact,
                Name = "Nom mis à jour",
            });
            t.Check("Mise à jour aboutie", result.Success && result.Value!.EntryId == "DIR-C-1" && result.Value!.Name == "Nom mis à jour");
            t.Check("Mise à jour journalisée", ctx.Audit.Has("DirectoryEntryUpdated", "Recorded"));
        }

        // Scenario (abuse): gestion refusée hors P05/P07 → 403 NEUTRE journalisé.
        {
            var ctx = new TestContext();
            var p04 = TestContext.Profile(Role.P04_DEPT);

            var result = ctx.Module.Directory.Upsert(p04, new UpsertDirectoryEntryCommand
            {
                Kind = DirectoryEntryKind.Contact,
                Name = "Tentative",
            });

            t.Check("Gestion hors rôle refusée (403 neutre)", result.Failure == FailureKind.Forbidden);
            t.Check("Tentative journalisée (UnauthorizedDirectoryManage)", ctx.Audit.HasSecurityEvent("UnauthorizedDirectoryManage"));
            t.Check("Aucune entrée enregistrée", ctx.Module.Directory
                .ListDirectory(TestContext.Profile(Role.P05_Support), new DirectoryQuery { Kind = DirectoryEntryKind.Contact }).Value!.Entries.Count == 0);
        }

        // Scenario (abuse): P03 (pivot) ne gère PAS l'annuaire (seuls P05/P07).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            var result = ctx.Module.Directory.Upsert(p03, new UpsertDirectoryEntryCommand
            {
                Kind = DirectoryEntryKind.Contact,
                Name = "Tentative P03",
            });
            t.Check("P03 ne gère pas l'annuaire (403)", result.Failure == FailureKind.Forbidden);
        }

        // Scenario (validation): nom vide → 422 avec champ (pas d'écriture).
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            var result = ctx.Module.Directory.Upsert(p05, new UpsertDirectoryEntryCommand
            {
                Kind = DirectoryEntryKind.Contact,
                Name = "   ",
            });
            t.Check("Nom vide → validation (422)", result.Failure == FailureKind.Validation && result.Field == "name");
        }

        // Scenario (état Erreur): store indisponible en lecture → Unavailable (reprise).
        {
            var ctx = new TestContext();
            var reader = TestContext.Profile(Role.P05_Support);
            ctx.DirectoryStore.SimulateReadUnavailable = true;
            var result = ctx.Module.Directory.ListDirectory(reader, new DirectoryQuery { Kind = DirectoryEntryKind.Contact });
            t.Check("Service indisponible → état Erreur (retry)", result.Failure == FailureKind.Unavailable);
        }
    }
}
