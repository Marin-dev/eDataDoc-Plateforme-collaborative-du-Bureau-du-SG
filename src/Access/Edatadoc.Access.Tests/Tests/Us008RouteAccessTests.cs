using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;

namespace Edatadoc.Access.Tests.Tests;

/// <summary>
/// US-008 — Table d'accès rôle → route (ADR-031/032). La projection <see cref="RouteAccessMap"/> reflète
/// EXACTEMENT l'autorisation serveur (§1.3 des contrats partagés) : un rôle ne « voit » que les routes
/// dérivées de la matrice / des rôles explicites. Sert de source de vérité au miroir front (lock de
/// concordance) et de défense en profondeur (le serveur reste l'autorité).
/// </summary>
public static class Us008RouteAccessTests
{
    // Table attendue §1.3 : routeKey → codes de profil (P0x) qui la voient. Vide = masqué pour tous sauf
    // ceux listés. Ces attendus DUPLIQUENT volontairement la table pour détecter toute dérive de RouteAccessMap.
    private static readonly (string Route, string[] Codes)[] Expected =
    {
        ("/",                 new[] { "P01", "P02", "P03", "P04", "P05", "P06", "P07" }),
        ("/calendrier",       new[] { "P01", "P02", "P03", "P04", "P05", "P06", "P07" }),
        ("/recherche",        new[] { "P01", "P02", "P03", "P04", "P05", "P06", "P07" }),
        ("/invitations",      new[] { "P02", "P03", "P05" }),
        ("/request-calendar", new[] { "P02", "P04", "P05", "P06" }), // US-095 — Submit (P04/P06) ∪ Decide (P02/P05)
        ("/request-centre",   new[] { "P04" }),
        ("/suivi-demandes",   new[] { "P03", "P05" }),
        ("/knowledge-centre", new[] { "P03", "P05" }),
        ("/mes-approbations", new[] { "P02" }), // US-055 — inbox « Mes approbations » (approbateur P02)
        ("/m/missions",       new[] { "P01", "P02", "P03", "P05", "P06" }),
        ("/audit",            new[] { "P07" }),
        ("/administration",   new[] { "P07" }),
        ("/notifications",    new[] { "P01", "P02", "P03", "P04", "P05", "P06", "P07" }),
    };

    // Persona front → identifiant de profil amorcé (P04 est cloisonné → P04-FIN, comme le résolveur host).
    private static readonly (string Code, string ProfileId)[] Personas =
    {
        ("P01", "P01"), ("P02", "P02"), ("P03", "P03"), ("P04", "P04-FIN"),
        ("P05", "P05"), ("P06", "P06"), ("P07", "P07"),
    };

    public static void Run(TestRunner t)
    {
        t.Section("US-008 — Table d'accès rôle → route (RouteAccessMap, ADR-032)");

        var ctx = new TestContext();
        var map = RouteAccessMap.Default(ctx.Module.Matrix);

        // Concordance complète route × persona avec la table §1.3 (IsAllowed).
        foreach (var (route, codes) in Expected)
        {
            foreach (var (code, profileId) in Personas)
            {
                var profile = ctx.Profile(profileId);
                var expected = codes.Contains(code);
                var actual = map.IsAllowed(profile, route);
                t.Check($"{code} · {route} → {(expected ? "visible" : "masqué")}", actual == expected);
            }
        }

        // AllowedRoutes(profile) == exactement les routes attendues pour ce persona (ordre non significatif).
        foreach (var (code, profileId) in Personas)
        {
            var profile = ctx.Profile(profileId);
            var got = map.AllowedRoutes(profile).OrderBy(r => r, StringComparer.Ordinal).ToArray();
            var want = Expected.Where(e => e.Codes.Contains(code)).Select(e => e.Route)
                .OrderBy(r => r, StringComparer.Ordinal).ToArray();
            t.Check($"AllowedRoutes({code}) == table §1.3", got.SequenceEqual(want));
        }

        // Défaut du constat corrigé : P01/P02/P06 ne voient PLUS « Request Centre » ni « Suivi des demandes ».
        foreach (var code in new[] { "P01", "P02", "P06" })
        {
            var profile = ctx.Profile(code);
            t.Check($"{code} ne voit pas /request-centre (défaut corrigé)", !map.IsAllowed(profile, "/request-centre"));
            t.Check($"{code} ne voit pas /suivi-demandes (défaut corrigé)", !map.IsAllowed(profile, "/suivi-demandes"));
        }

        // Positif de contrôle : P04 voit bien « Request Centre » (sa porte d'entrée).
        t.Check("P04 voit /request-centre", map.IsAllowed(ctx.Profile("P04-FIN"), "/request-centre"));

        // Route NON déclarée (route profonde) → autorisée par défaut ici (garde réelle = API serveur).
        t.Check("Route profonde non déclarée → autorisée (garde API en aval)",
            map.IsAllowed(ctx.Profile("P02"), "/missions/abc"));

        // La table est bien DÉRIVÉE de la matrice : /administration exige AdministerAccess (seul P07 l'a).
        t.Check("Cohérence matrice : /administration == AdministerAccess (P07 seul)",
            map.IsAllowed(ctx.Profile("P07"), "/administration")
            && !map.IsAllowed(ctx.Profile("P03"), "/administration")
            && ctx.Module.Matrix.IsPermitted(Role.P07_Admin, AccessAction.AdministerAccess));
    }
}
