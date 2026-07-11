using Edatadoc.Access.Domain;
using EDataDoc.Modules.Knowledge.Application;
using EDataDoc.Modules.Knowledge.Domain;

namespace EDataDoc.Modules.Knowledge.Tests.Tests;

/// <summary>US-081 — Parcourir le Knowledge Centre pour la réutilisation.</summary>
public static class Us081KnowledgeCentreTests
{
    /// <summary>Amorce un report enrichi PUIS publié (via la garde P07) et son entrée Knowledge Centre.</summary>
    private static void SeedPublishedReportEntry(TestContext ctx, string entryId, string reportId, string missionId,
        ConfidentialityLevel level = ConfidentialityLevel.PublicInternal, string? department = null)
    {
        var p07 = TestContext.Profile(Role.P07_Admin);
        ctx.SeedEnrichedReport(reportId, missionId, level);
        ctx.Module.Reports.Publish(p07, reportId);
        ctx.SeedReportEntry(entryId, "Rapport de mission", reportId, missionId, level, department);
    }

    public static void Run(TestRunner t)
    {
        t.Section("US-081 — Parcourir le Knowledge Centre");

        // Scenario: Parcours nominal — regroupé par catégorie.
        {
            var ctx = new TestContext();
            var reader = TestContext.Profile(Role.P03_DSG);
            SeedPublishedReportEntry(ctx, "KCE-1", "R-1", "M-1");
            ctx.SeedEntry("KCE-2", KnowledgeCategory.Template, "Template discours");
            ctx.SeedEntry("KCE-3", KnowledgeCategory.Reference, "Référence protocole");

            var result = ctx.Module.KnowledgeCentre.Browse(reader);

            t.Check("Parcours réussi", result.Success);
            t.Check("Entrées habilitées visibles", result.Value!.TotalVisible == 3);
            t.Check("Regroupées par catégorie", result.Value!.ByCategory.ContainsKey(KnowledgeCategory.MissionReport)
                && result.Value!.ByCategory.ContainsKey(KnowledgeCategory.Template)
                && result.Value!.ByCategory.ContainsKey(KnowledgeCategory.Reference));
        }

        // Scenario: Report Unpublished non visible (abuse) — son existence n'est pas exposée.
        {
            var ctx = new TestContext();
            var reader = TestContext.Profile(Role.P03_DSG);
            ctx.SeedEnrichedReport("R-9", "M-9");                 // enrichi mais NON publié
            ctx.SeedReportEntry("KCE-9", "Rapport confidentiel", "R-9", "M-9");

            var result = ctx.Module.KnowledgeCentre.Browse(reader);
            t.Check("Report Unpublished absent de toutes les catégories (R-REP-02)", result.Success && result.Value!.TotalVisible == 0);

            // Accès direct par identifiant refusé + journalisé (non-divulgation).
            var consult = ctx.Module.KnowledgeCentre.Consult(reader, "KCE-9");
            t.Check("Accès direct au report Unpublished → refus NEUTRE", consult.Failure == FailureKind.NotFound);
            t.Check("Tentative journalisée", ctx.Audit.HasSecurityEvent("UnauthorizedEntryAccess"));
        }

        // Scenario: Cloisonnement au parcours — entrée Finance non habilitée invisible.
        {
            var ctx = new TestContext();
            var reader = TestContext.Profile(Role.P03_DSG); // non habilité Finance/confidentiel
            ctx.SeedEntry("KCE-FIN", KnowledgeCategory.KeyCorporateDocument, "Budget mission",
                ConfidentialityLevel.Confidential, department: "Finance");

            var result = ctx.Module.KnowledgeCentre.Browse(reader);
            t.Check("Entrée cloisonnée Finance non affichée (R-SRC-02)", result.Success && result.Value!.TotalVisible == 0);

            var consult = ctx.Module.KnowledgeCentre.Consult(reader, "KCE-FIN");
            t.Check("Accès direct à l'entrée cloisonnée refusé", consult.Failure == FailureKind.NotFound);
            t.Check("Refus journalisé", ctx.Audit.HasSecurityEvent("UnauthorizedEntryAccess"));
        }

        // Scenario: Habilitation confidentielle → l'entrée devient visible pour un profil habilité.
        {
            var ctx = new TestContext();
            var cleared = TestContext.Profile(Role.P06_MissionHRFinance);
            ctx.KnowledgeAccess.ClearConfidential(cleared.ProfileId);
            ctx.KnowledgeAccess.ClearDepartment(cleared.ProfileId, "Finance");
            ctx.SeedEntry("KCE-FIN", KnowledgeCategory.KeyCorporateDocument, "Budget mission",
                ConfidentialityLevel.Confidential, department: "Finance");

            var result = ctx.Module.KnowledgeCentre.Browse(cleared);
            t.Check("Profil habilité voit l'entrée Finance confidentielle", result.Success && result.Value!.TotalVisible == 1);

            var consult = ctx.Module.KnowledgeCentre.Consult(cleared, "KCE-FIN");
            t.Check("Consultation autorisée journalisée", consult.Success && ctx.Audit.Has("KnowledgeEntryConsulted", "Recorded"));
        }

        // Scenario: État Vide avec sortie (aucun contenu autorisé).
        {
            var ctx = new TestContext();
            var reader = TestContext.Profile(Role.P04_DEPT);
            ctx.SeedEntry("KCE-C", KnowledgeCategory.Reference, "Doc confidentiel", ConfidentialityLevel.Confidential);

            var result = ctx.Module.KnowledgeCentre.Browse(reader);
            t.Check("État Vide (aucune entrée habilitée)", result.Success && result.Value!.IsEmpty);
        }

        // Scenario: État Erreur avec retry (service indisponible).
        {
            var ctx = new TestContext();
            var reader = TestContext.Profile(Role.P03_DSG);
            ctx.Catalog.SimulateReadUnavailable = true;

            var result = ctx.Module.KnowledgeCentre.Browse(reader);
            t.Check("Service indisponible → état Erreur (retry)", result.Failure == FailureKind.Unavailable);
        }

        // Scenario: US-081 pagination BORNÉE côté serveur (Back l.37 / NFR l.27) — pageSize clampée + hasMore.
        {
            var ctx = new TestContext();
            var reader = TestContext.Profile(Role.P03_DSG);
            ctx.SeedEntry("KCE-A", KnowledgeCategory.Template, "Modèle A");
            ctx.SeedEntry("KCE-B", KnowledgeCategory.Template, "Modèle B");
            ctx.SeedEntry("KCE-C", KnowledgeCategory.Template, "Modèle C");

            // Page 1, taille 2 → 2 rendus, total=3, hasMore=true.
            var p1 = ctx.Module.KnowledgeCentre.Browse(reader,
                new KnowledgeCentreBrowseQuery { Page = 1, PageSize = 2 });
            var page1Count = p1.Value!.ByCategory.Values.Sum(v => v.Count);
            t.Check("Page 1 (taille 2) → 2 entrées, total 3, hasMore", page1Count == 2 && p1.Value!.TotalVisible == 3 && p1.Value!.HasMore);

            // Page 2 → le reste (1), hasMore=false.
            var p2 = ctx.Module.KnowledgeCentre.Browse(reader,
                new KnowledgeCentreBrowseQuery { Page = 2, PageSize = 2 });
            var page2Count = p2.Value!.ByCategory.Values.Sum(v => v.Count);
            t.Check("Page 2 → reste (1), hasMore=false", page2Count == 1 && !p2.Value!.HasMore);
        }

        // Scenario: US-081 bornage des paramètres (SEC l.31) — page<1 et pageSize hors bornes normalisés.
        {
            var ctx = new TestContext();
            var reader = TestContext.Profile(Role.P03_DSG);
            ctx.SeedEntry("KCE-A", KnowledgeCategory.Reference, "Réf A");

            var borned = ctx.Module.KnowledgeCentre.Browse(reader,
                new KnowledgeCentreBrowseQuery { Page = 0, PageSize = 9999 });
            t.Check("Page < 1 ramenée à 1", borned.Value!.Page == 1);
            t.Check("PageSize borné au plafond dur", borned.Value!.PageSize == KnowledgeCentreBrowseQuery.MaxPageSize);
        }

        // Scenario: US-081 facette catégorie — ne renvoie que la catégorie demandée (affinage, pas contournement).
        {
            var ctx = new TestContext();
            var reader = TestContext.Profile(Role.P03_DSG);
            ctx.SeedEntry("KCE-T", KnowledgeCategory.Template, "Modèle discours");
            ctx.SeedEntry("KCE-R", KnowledgeCategory.Reference, "Référence protocole");

            var onlyTemplates = ctx.Module.KnowledgeCentre.Browse(reader,
                new KnowledgeCentreBrowseQuery { Category = KnowledgeCategory.Template });
            t.Check("Facette Template → uniquement Template", onlyTemplates.Value!.TotalVisible == 1
                && onlyTemplates.Value!.ByCategory.ContainsKey(KnowledgeCategory.Template)
                && !onlyTemplates.Value!.ByCategory.ContainsKey(KnowledgeCategory.Reference));
        }

        // ────────────────────────────────────────────────────────────────────────────────────────
        //  E5 (T-E5-KNOWLEDGE-CONTENT-READ) — CONTENU texte d'une entrée servi derrière la MÊME garde
        //  que la consultation (endpoint /content, visualiseur E4). 200 propriétaire, 404 NEUTRE hors périmètre.
        // ────────────────────────────────────────────────────────────────────────────────────────

        // Scenario: Contenu — le propriétaire habilité lit le CORPS réel (200) ; la lecture est journalisée.
        {
            var ctx = new TestContext();
            var reader = TestContext.Profile(Role.P03_DSG);
            ctx.SeedEntry("KCE-BODY", KnowledgeCategory.Reference, "Référence protocole",
                body: "Rappel des usages protocolaires : ordre de préséance et formules d'adresse.");

            var content = ctx.Module.KnowledgeCentre.ConsultContent(reader, "KCE-BODY");
            t.Check("Contenu autorisé (propriétaire habilité) → 200 + corps réel",
                content.Success && content.Value!.Contains("ordre de préséance"));
            t.Check("Lecture de contenu journalisée", ctx.Audit.Has("KnowledgeEntryContentRead", "Recorded"));

            // Consult porte AUSSI le corps (cohérence detail view E5).
            var consult = ctx.Module.KnowledgeCentre.Consult(reader, "KCE-BODY");
            t.Check("Consult détail porte le corps texte (E5)", consult.Success && (consult.Value!.Body?.Contains("préséance") ?? false));
        }

        // Scenario: Contenu — entrée sans corps → 200 + chaîne vide (rétro-compatible, jamais d'erreur).
        {
            var ctx = new TestContext();
            var reader = TestContext.Profile(Role.P03_DSG);
            ctx.SeedEntry("KCE-NOBODY", KnowledgeCategory.Template, "Modèle sans corps");

            var content = ctx.Module.KnowledgeCentre.ConsultContent(reader, "KCE-NOBODY");
            t.Check("Entrée sans corps → 200 + chaîne vide (rétro-compatible)", content.Success && content.Value == string.Empty);
        }

        // Scenario: GARDE contenu — cloisonnement Department non habilité → 404 NEUTRE + journalisé (aucune fuite).
        {
            var ctx = new TestContext();
            var reader = TestContext.Profile(Role.P03_DSG); // non habilité Finance/confidentiel
            ctx.SeedEntry("KCE-FIN", KnowledgeCategory.KeyCorporateDocument, "Budget mission",
                ConfidentialityLevel.Confidential, department: "Finance",
                body: "Hypothèses budgétaires sensibles — ne doit jamais fuiter hors périmètre.");

            var content = ctx.Module.KnowledgeCentre.ConsultContent(reader, "KCE-FIN");
            var absent = ctx.Module.KnowledgeCentre.ConsultContent(reader, "KCE-INEXISTANT");
            t.Check("Contenu hors périmètre → 404 NEUTRE", content.Failure == FailureKind.NotFound);
            t.Check("Hors périmètre indistinct d'un introuvable (même 404 — aucun oracle)", content.Failure == absent.Failure);
            t.Check("Tentative de lecture de contenu hors périmètre journalisée (Denied)",
                ctx.Audit.HasSecurityEvent("UnauthorizedEntryAccess"));
        }

        // Scenario: GARDE contenu — Mission Report NON publié → 404 NEUTRE (R-REP-02 appliquée aussi au contenu).
        {
            var ctx = new TestContext();
            var reader = TestContext.Profile(Role.P03_DSG);
            ctx.SeedEnrichedReport("R-UP", "M-UP");             // enrichi mais NON publié
            ctx.SeedReportEntry("KCE-UNPUB", "Rapport confidentiel", "R-UP", "M-UP");

            var content = ctx.Module.KnowledgeCentre.ConsultContent(reader, "KCE-UNPUB");
            t.Check("Contenu d'un report non publié → 404 NEUTRE (R-REP-02)", content.Failure == FailureKind.NotFound);
        }

        // Scenario: GARDE contenu — profil habilité C3/Finance lit le contenu cloisonné (200).
        {
            var ctx = new TestContext();
            var cleared = TestContext.Profile(Role.P06_MissionHRFinance);
            ctx.KnowledgeAccess.ClearConfidential(cleared.ProfileId);
            ctx.KnowledgeAccess.ClearDepartment(cleared.ProfileId, "Finance");
            ctx.SeedEntry("KCE-FIN2", KnowledgeCategory.KeyCorporateDocument, "Dossier Finance",
                ConfidentialityLevel.HighlyConfidential, department: "Finance", body: "Contenu financier réservé aux habilités C3.");

            var content = ctx.Module.KnowledgeCentre.ConsultContent(cleared, "KCE-FIN2");
            t.Check("Profil habilité C3/Finance lit le contenu cloisonné (200)",
                content.Success && content.Value!.Contains("réservé aux habilités C3"));
        }
    }
}
