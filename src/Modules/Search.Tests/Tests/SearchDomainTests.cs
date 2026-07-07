using Edatadoc.Access.Domain;
using EDataDoc.Modules.Search.Domain;

namespace EDataDoc.Modules.Search.Tests.Tests;

/// <summary>
/// L1 domaine BC-07 — normalisation/validation du terme (bornes serveur) et matching léger non-IA
/// (R-SRC-01). Ces tests protègent les invariants indépendamment de la couche application.
/// </summary>
public static class SearchDomainTests
{
    public static void Run(TestRunner t)
    {
        t.Section("L1 — SearchTerm (validation + normalisation serveur)");

        // Normalisation : trim, minuscules, espaces compactés → forme déterministe (audit + matching).
        {
            var term = SearchTerm.Create("  Note   DE  Synthèse  ");
            t.Check("Trim + minuscules + compaction des espaces", term.Value == "note de synthèse");
            t.Check("Jetons extraits pour le matching (3)", term.Tokens.Count == 3);
        }

        // Bornes de sécurité : vide / blanc / trop long / caractères de contrôle → refus (validation serveur).
        t.Throws<SearchValidationException>("Requête null refusée", () => SearchTerm.Create(null));
        t.Throws<SearchValidationException>("Requête vide refusée", () => SearchTerm.Create("   "));
        t.Throws<SearchValidationException>(
            "Requête au-delà de la borne de longueur refusée",
            () => SearchTerm.Create(new string('a', SearchTerm.MaxLength + 1)));
        t.Throws<SearchValidationException>(
            "Caractère de contrôle refusé (anti-injection de logs/requête)",
            () => SearchTerm.Create("note\nde synthèse"));

        t.Section("L1 — SearchIndexEntry.Matches (léger, non-IA)");

        var entry = new SearchIndexEntry(
            "E1", SearchKind.Document, "Note de synthèse Protocole",
            new[] { "briefing", "2026" }, Department.Of("Protocol"),
            ConfidentialityLevel.PublicInternal, MissionRef: "M-42", SourceBoundedContext: "BC-06");

        t.Check("Correspond quand tous les jetons sont présents (titre)", entry.Matches(SearchTerm.Create("note synthèse")));
        t.Check("Insensible à la casse et à l'accent de saisie compacté", entry.Matches(SearchTerm.Create("NOTE")));
        t.Check("Correspond sur un mot-clé indexé", entry.Matches(SearchTerm.Create("briefing")));
        t.Check("Correspond sur la référence de mission", entry.Matches(SearchTerm.Create("m-42")));
        t.Check("Ne correspond PAS si un jeton manque (ET logique)", !entry.Matches(SearchTerm.Create("note absente")));
        t.Check("Ne correspond pas à un terme sans rapport", !entry.Matches(SearchTerm.Create("finance")));
    }
}
