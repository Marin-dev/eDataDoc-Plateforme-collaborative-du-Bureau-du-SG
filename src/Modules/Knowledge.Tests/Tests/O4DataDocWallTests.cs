using Edatadoc.Access.Domain;
using EDataDoc.Modules.Knowledge.Application;
using EDataDoc.Modules.Knowledge.Domain;

namespace EDataDoc.Modules.Knowledge.Tests.Tests;

/// <summary>O4 — DataDoc Wall : fil d'annonces cloisonné (lecture) + publication réservée (P03/P07, garde serveur).</summary>
public static class O4DataDocWallTests
{
    public static void Run(TestRunner t)
    {
        t.Section("O4 — DataDoc Wall");

        // Scenario: Fil nominal — annonces habilitées en ordre anté-chronologique.
        {
            var ctx = new TestContext();
            var reader = TestContext.Profile(Role.P04_DEPT);
            ctx.SeedWallPost("WPO-1", "Ancienne", "corps", WallPostCategory.Information, daysAgo: 5);
            ctx.SeedWallPost("WPO-2", "Récente", "corps", WallPostCategory.Announcement, daysAgo: 1);

            var result = ctx.Module.Wall.ListPosts(reader);

            t.Check("Fil chargé", result.Success);
            t.Check("Deux annonces habilitées visibles", result.Value!.Posts.Count == 2);
            t.Check("Ordre anté-chronologique (plus récente d'abord)", result.Value!.Posts[0].PostId == "WPO-2");
        }

        // Scenario: État Vide (aucune annonce) → sortie côté UI.
        {
            var ctx = new TestContext();
            var reader = TestContext.Profile(Role.P04_DEPT);

            var result = ctx.Module.Wall.ListPosts(reader);
            t.Check("Aucune annonce → état Vide", result.Success && result.Value!.IsEmpty);
        }

        // Scenario: Cloisonnement (R-ACC-04) — annonce HR confidentielle non rendue pour un profil non habilité.
        {
            var ctx = new TestContext();
            var reader = TestContext.Profile(Role.P04_DEPT); // non habilité HR/confidentiel
            ctx.SeedWallPost("WPO-PUB", "Publique", "corps", WallPostCategory.Announcement);
            ctx.SeedWallPost("WPO-HR", "Note RH", "corps", WallPostCategory.Information,
                ConfidentialityLevel.Confidential, department: "HR");

            var result = ctx.Module.Wall.ListPosts(reader);
            t.Check("Annonce HR cloisonnée non rendue (pas grisée)", result.Success
                && result.Value!.Posts.Count == 1
                && result.Value!.Posts.All(p => p.PostId != "WPO-HR"));
        }

        // Scenario: Habilitation → l'annonce cloisonnée devient visible pour un profil habilité.
        {
            var ctx = new TestContext();
            var cleared = TestContext.Profile(Role.P06_MissionHRFinance);
            ctx.KnowledgeAccess.ClearConfidential(cleared.ProfileId);
            ctx.KnowledgeAccess.ClearDepartment(cleared.ProfileId, "HR");
            ctx.SeedWallPost("WPO-HR", "Note RH", "corps", WallPostCategory.Information,
                ConfidentialityLevel.Confidential, department: "HR");

            var result = ctx.Module.Wall.ListPosts(cleared);
            t.Check("Profil habilité voit l'annonce HR confidentielle", result.Success && result.Value!.Posts.Count == 1);
        }

        // Scenario: Publication nominale (P03) — horodatage serveur + trace BC-10.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);

            var result = ctx.Module.Wall.Publish(p03, new PublishWallPostCommand
            {
                Title = "Nouvelle procédure",
                Body = "Merci d'utiliser la version 2.",
                Category = WallPostCategory.Announcement,
            });

            t.Check("Annonce publiée (P03)", result.Success);
            t.Check("Auteur nominatif = profil serveur", result.Value!.PublishedBy == p03.ProfileId);
            t.Check("Horodatage serveur figé", result.Value!.PublishedAt == ctx.Clock.UtcNow);
            t.Check("Publication journalisée (BC-10)", ctx.Audit.Has("WallPostPublished", "Recorded"));
            t.Check("Annonce présente dans le fil", ctx.Module.Wall.ListPosts(p03).Value!.Posts.Count == 1);
        }

        // Scenario: Publication P07 (Admin DataDoc) autorisée.
        {
            var ctx = new TestContext();
            var p07 = TestContext.Profile(Role.P07_Admin);
            var result = ctx.Module.Wall.Publish(p07, new PublishWallPostCommand { Title = "Info", Body = "corps" });
            t.Check("P07 peut publier une annonce", result.Success);
        }

        // Scenario (abuse): publication refusée hors P03/P07 → 403 NEUTRE journalisé.
        {
            var ctx = new TestContext();
            var p04 = TestContext.Profile(Role.P04_DEPT);

            var result = ctx.Module.Wall.Publish(p04, new PublishWallPostCommand { Title = "Tentative", Body = "corps" });

            t.Check("Publication hors rôle refusée (403 neutre)", result.Failure == FailureKind.Forbidden);
            t.Check("Tentative journalisée (UnauthorizedWallPublish)", ctx.Audit.HasSecurityEvent("UnauthorizedWallPublish"));
            t.Check("Aucune annonce enregistrée", ctx.Module.Wall.ListPosts(TestContext.Profile(Role.P03_DSG)).Value!.Posts.Count == 0);
        }

        // Scenario (validation): titre vide → 422 avec champ (pas d'écriture).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            var result = ctx.Module.Wall.Publish(p03, new PublishWallPostCommand { Title = "  ", Body = "corps" });
            t.Check("Titre vide → validation (422)", result.Failure == FailureKind.Validation && result.Field == "title");
        }

        // Scenario (anti-XSS au sink): le corps est STOCKÉ tel quel (balisage non exécuté ; échappement au rendu).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            var payload = "Corps <script>alert('xss')</script> de démonstration.";

            var result = ctx.Module.Wall.Publish(p03, new PublishWallPostCommand { Title = "Titre", Body = payload });
            t.Check("Corps conservé brut (neutralisation au sink, pas au stockage)", result.Success && result.Value!.Body == payload);
        }

        // Scenario (état Erreur): store indisponible en lecture → Unavailable (reprise).
        {
            var ctx = new TestContext();
            var reader = TestContext.Profile(Role.P03_DSG);
            ctx.WallStore.SimulateReadUnavailable = true;

            var result = ctx.Module.Wall.ListPosts(reader);
            t.Check("Service indisponible → état Erreur (retry)", result.Failure == FailureKind.Unavailable);
        }
    }
}
