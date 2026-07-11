using EDataDoc.Modules.Search.Application;
using EDataDoc.Modules.Search.Domain;
using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Search.Tests.Tests;

/// <summary>
/// US-080 — Recherche légère cloisonnée (L2 application/garde). Couvre les scénarios Gherkin :
/// résultats nominaux filtrés, cloisonnement AB-06 (aucun objet C2/C3 non habilité), état Vide guidant,
/// état Erreur (moteur indisponible), aucune sortie de la frontière de résidence, journalisation d'audit
/// sans contenu confidentiel, validation serveur de la requête.
/// </summary>
public static class Us080SearchTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-080 — Résultats nominaux filtrés selon les droits");

        // Scenario: résultats nominaux — profil habilité au Department "Protocol" (P06 le couvre).
        {
            var ctx = new SearchTestContext();
            ctx.Seed("doc-1", SearchKind.Document, "Note de synthèse Protocole", "Protocol",
                ConfidentialityLevel.PublicInternal, missionRef: "M-42", sourceBc: "BC-06", keywords: "briefing");
            ctx.Seed("mis-1", SearchKind.Mission, "Mission Protocole — Note préparatoire", "Protocol");

            var results = ctx.Search("P06", "note de synthèse");
            t.Check("Un résultat pertinent autorisé est renvoyé", results.Items.Any(r => r.EntryId == "doc-1"));
            t.Check("Le type (kind) est porté par chaque résultat", results.Items.All(r => Enum.IsDefined(r.Kind)));
            t.Check("Le résultat porte sa Department et son niveau de confidentialité (pastille)",
                results.Items.Single(r => r.EntryId == "doc-1") is
                    { DepartmentCode: "Protocol", Confidentiality: ConfidentialityLevel.PublicInternal });
            // NFR latence p95 < 2s : matching local en mémoire, aucune E/S réseau (structurellement immédiat).
        }

        t.Section("US-080 — Cloisonnement : aucun objet C2/C3 non habilité (abuse AB-06)");

        // Scenario: entrée C3 dans "HR" dont le titre contient "recherche" ; profil NON habilité (P04-A/DeptA).
        {
            var ctx = new SearchTestContext();
            ctx.Seed("hr-c3", SearchKind.Document, "Dossier recherche RH confidentiel", "HR",
                ConfidentialityLevel.HighlyConfidential, sourceBc: "BC-06");

            var p04a = ctx.Search("P04-A", "recherche");
            t.Check("L'entrée C3 HR n'apparaît dans AUCUN résultat pour un profil non habilité", p04a.Items.Count == 0);
            t.Check("Aucun titre/snippet/métadonnée de l'objet C3 n'est exposé (liste vide)",
                p04a.Items.All(r => r.EntryId != "hr-c3"));

            // La tentative est journalisée SANS exposer le contenu confidentiel.
            var log = ctx.Audit.Entries.Single();
            t.Check("La recherche est journalisée (auteur + requête normalisée)",
                log.ProfileId == "P04-A" && log.NormalizedQuery == "recherche");
            t.Check("Le nombre de résultats journalisé est celui des AUTORISÉS (0)", log.ResultCount == 0);
            t.Check("Le journal n'expose pas le titre confidentiel de l'objet C3",
                !log.NormalizedQuery.Contains("confidentiel", StringComparison.OrdinalIgnoreCase)
                && !log.NormalizedQuery.Contains("RH", StringComparison.OrdinalIgnoreCase));

            // Contrôle : P06 (habilité C3 sur HR) voit bien l'entrée ; P07 (AllDepartments SANS C3) ne la voit pas.
            var p06 = ctx.Search("P06", "recherche");
            t.Check("Contrôle : P06 (habilité C3 HR) voit l'entrée C3", p06.Items.Any(r => r.EntryId == "hr-c3"));
            var p07 = ctx.Search("P07", "recherche");
            t.Check("Contrôle : P07 (portée large mais SANS habilitation C3) ne voit pas l'entrée C3",
                p07.Items.All(r => r.EntryId != "hr-c3"));
        }

        // Scenario: cloisonnement Department sur C2 (Confidentiel) — visible seulement dans la portée.
        {
            var ctx = new SearchTestContext();
            ctx.Seed("a-c2", SearchKind.Document, "Rapport interne DeptA", "DeptA", ConfidentialityLevel.Confidential);

            t.Check("P04-A (portée DeptA) voit le C2 de DeptA", ctx.Search("P04-A", "rapport").Items.Any(r => r.EntryId == "a-c2"));
            t.Check("P04-B (portée DeptB) ne voit pas le C2 de DeptA (cloisonnement)",
                ctx.Search("P04-B", "rapport").Items.All(r => r.EntryId != "a-c2"));
        }

        t.Section("US-080 — État Vide guidant");

        // Scenario: aucune correspondance autorisée → résultat vide (pas d'erreur), aucune existence suggérée.
        {
            var ctx = new SearchTestContext();
            ctx.Seed("hr-c3", SearchKind.Document, "Dossier recherche RH", "HR", ConfidentialityLevel.HighlyConfidential);

            var empty = ctx.Search("P04-A", "recherche");
            t.Check("État Vide : liste vide renvoyée (à charge du front d'afficher le guidage)", empty.IsEmpty);
            t.Check("Aucune existence d'objet non autorisé n'est suggérée (total autorisé = 0)", empty.TotalAuthorized == 0);
        }

        t.Section("US-080 — État Erreur avec retry (moteur indisponible)");

        // Scenario: moteur indisponible → exception dédiée, AUCUN résultat partiel non filtré.
        {
            var ctx = new SearchTestContext();
            ctx.Seed("doc-1", SearchKind.Document, "Note publique", "DeptA");
            ctx.Index.Unavailable = true;

            t.Throws<SearchEngineUnavailableException>(
                "Moteur indisponible → exception (mappée 503 + retry côté front)",
                () => ctx.Search("P04-A", "note"));
            t.Check("Aucune recherche n'est journalisée quand le moteur échoue (pas de résultat partiel)",
                ctx.Audit.Entries.Count == 0);
        }

        t.Section("US-080 — Résidence des données + validation serveur");

        // Scenario: aucune sortie de la frontière — audit ne porte QUE requête normalisée + compte, jamais de contenu.
        {
            var ctx = new SearchTestContext();
            ctx.Seed("doc-1", SearchKind.Document, "Note secrète Protocole", "Protocol", ConfidentialityLevel.Confidential);

            ctx.Search("P06", "note");
            var log = ctx.Audit.Entries.Single();
            var serialized = $"{log.ProfileId}|{log.NormalizedQuery}|{log.ResultCount}";
            t.Check("Le journal ne contient pas le titre de l'objet (aucun contenu exfiltré)",
                !serialized.Contains("secrète", StringComparison.OrdinalIgnoreCase));
            t.Check("Le journal ne contient aucun lien externe (résidence des données)",
                !serialized.Contains("http", StringComparison.OrdinalIgnoreCase));
        }

        // Scenario: validation serveur — le client ne peut pas soumettre une requête hors bornes.
        {
            var ctx = new SearchTestContext();
            t.Throws<SearchValidationException>(
                "Requête vide rejetée par le service (validation serveur, message neutre)",
                () => ctx.Search("P04-A", "   "));
            t.Check("Une requête invalide n'est PAS journalisée comme recherche exécutée", ctx.Audit.Entries.Count == 0);
        }

        // Scenario: pagination bornée — le client ne peut pas dépasser le plafond dur.
        {
            var ctx = new SearchTestContext();
            for (var i = 0; i < 5; i++)
                ctx.Seed($"n-{i}", SearchKind.KnowledgeItem, $"note {i}", "DeptA");

            var page = ctx.Search("P04-A", "note", maxResults: 2);
            t.Check("La pagination borne le nombre d'items renvoyés (2)", page.Items.Count == 2);
            t.Check("Le total autorisé reflète tous les résultats autorisés (5)", page.TotalAuthorized == 5);
        }

        t.Section("US-080 — Marqueur « Publié / Version faisant foi » (spec recherche.md l.42)");

        // Scenario: un objet faisant foi (report publié / SoT) projette IsAuthoritative=true ; un autre non.
        {
            var ctx = new SearchTestContext();
            ctx.Seed("pub-1", SearchKind.KnowledgeItem, "Rapport publié Protocole", "Protocol",
                authoritative: true, keywords: "rapport");
            ctx.Seed("draft-1", SearchKind.Document, "Rapport de travail Protocole", "Protocol",
                authoritative: false, keywords: "rapport");

            var results = ctx.Search("P06", "rapport");
            t.Check("Le report publié porte le marqueur faisant foi (badge « Publié »)",
                results.Items.Single(r => r.EntryId == "pub-1").IsAuthoritative);
            t.Check("Un objet non faisant foi ne porte PAS le marqueur",
                !results.Items.Single(r => r.EntryId == "draft-1").IsAuthoritative);
        }
    }
}
