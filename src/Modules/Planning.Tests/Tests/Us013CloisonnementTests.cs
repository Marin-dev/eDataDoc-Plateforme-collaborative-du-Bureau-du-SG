using Edatadoc.Access.Domain;
using EDataDoc.Modules.Planning.Application;

namespace EDataDoc.Modules.Planning.Tests.Tests;

/// <summary>US-013 — Cloisonner le calendrier interne/confidentiel du SG [INTÉGRATION BC-08].</summary>
public static class Us013CloisonnementTests
{
    private static readonly DateTimeOffset From = new(2026, 8, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset To = new(2026, 9, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset InWindow = new(2026, 8, 15, 10, 0, 0, TimeSpan.Zero);

    public static void Run(TestRunner t)
    {
        t.Section("US-013 — Cloisonnement calendrier interne/confidentiel + recherche sans fuite");

        // Scenario: Le groupe restreint (P02) voit le périmètre confidentiel (calendrier + recherche).
        {
            var ctx = new TestContext();
            var p02 = TestContext.Profile(Role.P02_SGM);
            var c3 = ctx.Seed("Négociation secrète", ConfidentialityLevel.HighlyConfidential, InWindow, InWindow.AddHours(1));

            var cal = ctx.Module.Calendar.GetCalendar(p02, From, To);
            var search = ctx.Module.Search.Search(p02, "Négociation");
            t.Check("P02 voit l'engagement C3 dans le calendrier", cal.Value!.Any(i => i.EngagementId == c3.Id.Value));
            t.Check("P02 retrouve l'engagement C3 par la recherche", search.Value!.Any(i => i.EngagementId == c3.Id.Value));
        }

        // Scenario: Réconciliation DEC-0074 - le groupe restreint = {P01, P02, P03} (matrice BC-08).
        // P03 (orchestrateur) VOIT désormais le C2 ; un rôle hors groupe (P05) ne le voit pas.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            var p05 = TestContext.Profile(Role.P05_Support);
            var c2 = ctx.Seed("Point interne", ConfidentialityLevel.Confidential, InWindow, InWindow.AddHours(1));

            var calP03 = ctx.Module.Calendar.GetCalendar(p03, From, To);
            var calP05 = ctx.Module.Calendar.GetCalendar(p05, From, To);
            t.Check("P03 (groupe restreint réconcilié DEC-0074) voit le C2",
                calP03.Value!.Any(i => i.EngagementId == c2.Id.Value));
            t.Check("P05 (hors groupe restreint) ne voit pas le C2 (non rendu, non présent)",
                calP05.Value!.All(i => i.EngagementId != c2.Id.Value));
        }

        // Scenario: Abuse AB-06 - recherche ne fuit pas un engagement confidentiel (SEC-REQ-10).
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            ctx.Seed("Rendez-vous ultra sensible", ConfidentialityLevel.HighlyConfidential, InWindow, InWindow.AddHours(1));

            var search = ctx.Module.Search.Search(p05, "ultra sensible");
            t.Check("P05 : aucun résultat correspondant au C3", search.Value!.Count == 0);
            t.Check("Aucun compteur/suggestion ne révèle l'existence (liste strictement vide)",
                search.Success && search.Value!.Count == 0);
            // R-AUDIT-02 : la TENTATIVE hors périmètre (terme ayant matché un C3 non visible) est TRACÉE côté
            // serveur — sans révéler quoi que ce soit au client (résultats inchangés, vides).
            t.Check("Tentative de recherche hors périmètre journalisée (Denied)",
                ctx.Audit.HasSecurityEvent("OutOfScopeSearch"));
            t.Check("La trace ne contient jamais le terme brut (longueur seule, R-NOT-01)",
                ctx.Audit.Entries.All(e => e.Detail is null || !e.Detail.Contains("ultra")));
        }

        // Scenario: R-AUDIT-02 - accès confidentiel via recherche journalisé pour un profil habilité (US-013).
        {
            var ctx = new TestContext();
            var p02 = TestContext.Profile(Role.P02_SGM);
            ctx.Seed("Dossier confidentiel SG", ConfidentialityLevel.Confidential, InWindow, InWindow.AddHours(1));

            var search = ctx.Module.Search.Search(p02, "Dossier confidentiel");
            t.Check("P02 obtient le résultat confidentiel", search.Value!.Count == 1);
            t.Check("Accès confidentiel via recherche journalisé (Permitted)",
                ctx.Audit.Has("ConfidentialSearchAccessed", "Permitted"));
        }

        // Scenario: R-AUDIT-02 - une recherche purement publique n'émet AUCUNE trace confidentielle (pas de bruit).
        {
            var ctx = new TestContext();
            var p02 = TestContext.Profile(Role.P02_SGM);
            ctx.Seed("Réunion publique", ConfidentialityLevel.PublicInternal, InWindow, InWindow.AddHours(1));

            ctx.Module.Search.Search(p02, "Réunion publique");
            t.Check("Aucune trace d'accès confidentiel pour une recherche publique",
                !ctx.Audit.Has("ConfidentialSearchAccessed", "Permitted"));
            t.Check("Aucune trace de tentative hors périmètre pour une recherche publique",
                !ctx.Audit.HasSecurityEvent("OutOfScopeSearch"));
        }

        // Scenario: Décision d'accès portée par le serveur (R-ACC-02) - la visibilité dépend du profil, pas d'un paramètre client.
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            var p02 = TestContext.Profile(Role.P02_SGM);
            ctx.Seed("Confidentiel agenda SG", ConfidentialityLevel.Confidential, InWindow, InWindow.AddHours(1));

            // La commande de recherche NE porte AUCUN champ « niveau d'accès » : seule l'identité serveur décide.
            var asP05 = ctx.Module.Search.Search(p05, "Confidentiel agenda");
            var asP02 = ctx.Module.Search.Search(p02, "Confidentiel agenda");
            t.Check("Même terme, profil non habilité (P05) → 0 résultat", asP05.Value!.Count == 0);
            t.Check("Même terme, profil habilité (P02) → visible", asP02.Value!.Count == 1);
        }

        // Scenario: État Vide de recherche sans fuite (indistinguable d'une absence réelle).
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            ctx.Seed("Uniquement confidentiel", ConfidentialityLevel.HighlyConfidential, InWindow, InWindow.AddHours(1));

            var onlyConfidential = ctx.Module.Search.Search(p05, "Uniquement confidentiel");
            var trulyAbsent = ctx.Module.Search.Search(p05, "terme-inexistant-xyz");
            t.Check("Recherche ne matchant que du confidentiel → Vide",
                onlyConfidential.Success && onlyConfidential.Value!.Count == 0);
            t.Check("État Vide identique à une absence réelle de résultat",
                onlyConfidential.Value!.Count == trulyAbsent.Value!.Count && onlyConfidential.Success == trulyAbsent.Success);
        }
    }
}
