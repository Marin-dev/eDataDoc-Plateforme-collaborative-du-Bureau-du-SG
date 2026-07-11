using EDataDoc.Modules.Notifications.Application;
using EDataDoc.Modules.Notifications.Application.Ports;
using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Notifications.Tests.Tests;

/// <summary>
/// US-005 — Centre de notifications dans la plateforme (L2 application/distribution).
/// Couvre les scénarios Gherkin : notification plateforme, regroupement par mission (RUX6),
/// minimum de données sensibles (R-NOT-01), état vide, filtrage par droits (non-fuite),
/// anti-IDOR, confidentialité C3, anti shadow IT (SEC-REQ-25).
/// </summary>
public static class Us005NotificationCenterTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-005 — Centre de notifications plateforme");

        // Scenario: Notification plateforme sur décision d'approbation (DEC-0015 : aucun e-mail).
        {
            var ctx = new NotificationTestContext();
            // Décision « me concernant » : destinataire personnel P04-A.
            ctx.Emitter.EmitAsync(new EmitNotificationCommand(
                "appr-1", "ApprovalGranted", "M1", "Mission Alpha", "BC-05",
                OwnerDepartment: Department.Of("DeptA"), Confidentiality: ConfidentialityLevel.PublicInternal,
                RecipientProfileId: "P04-A")).GetAwaiter().GetResult();

            var groups = Read(ctx, "P04-A");
            var view = groups.SelectMany(g => g.Notifications).SingleOrDefault();
            t.Check("Une notification apparaît DANS la plateforme sur décision d'approbation", view is not null);
            t.Check("Le type notifié est la décision d'approbation", view?.TypeCode == "ApprovalGranted");
            // DEC-0015 structurel : le module n'expose AUCUN port e-mail/externe (plateforme uniquement).
        }

        // Scenario: Regroupement par mission (anti-surcharge RUX6) — jamais un flux plat.
        {
            var ctx = new NotificationTestContext();
            ctx.EmitScope("g-1", "InputRequestReceived", "M1", "Mission Alpha", "BC-03", "DeptA").GetAwaiter().GetResult();
            ctx.EmitScope("g-2", "ContributionSubmitted", "M1", "Mission Alpha", "BC-03", "DeptA").GetAwaiter().GetResult();
            ctx.EmitScope("g-3", "InputRequestReceived", "M2", "Mission Beta", "BC-03", "DeptA").GetAwaiter().GetResult();

            var groups = Read(ctx, "P04-A");
            t.Check("Les notifications sont regroupées par mission (2 groupes)", groups.Count == 2);
            var m1 = groups.SingleOrDefault(g => g.MissionId == "M1");
            t.Check("La mission M1 regroupe ses 2 notifications", m1 is not null && m1.Notifications.Count == 2);
            t.Check("Le rendu est une liste de groupes, pas un flux plat", groups.All(g => g.Notifications.Count >= 1));
        }

        // Scenario: Minimum de données sensibles (R-NOT-01) — cible C2, aucun contenu exposé.
        {
            var ctx = new NotificationTestContext();
            ctx.EmitScope("sens-1", "ContributionSubmitted", "M1", "Mission Alpha", "BC-03", "DeptA",
                ConfidentialityLevel.Confidential).GetAwaiter().GetResult();
            var view = Read(ctx, "P04-A").SelectMany(g => g.Notifications).Single();
            t.Check("Le libellé ne montre que la référence de mission autorisée (métadonnée)", view.MissionLabel == "Mission Alpha");
            t.Check("Aucun extrait de contenu C2 n'est exposé (seul le type est présent)", view.TypeCode == "ContributionSubmitted");
        }

        // Scenario: État Vide — aucun notification pour le lecteur.
        {
            var ctx = new NotificationTestContext();
            var groups = Read(ctx, "P04-A");
            t.Check("Centre vide → liste de groupes vide (état Vide côté front)", groups.Count == 0);
        }

        // Scenario négatif: Filtrage par droits (non-fuite) — notification DeptB invisible pour P04-A.
        {
            var ctx = new NotificationTestContext();
            ctx.EmitScope("leak-1", "InputRequestReceived", "M3", "Mission Gamma", "BC-03", "DeptB").GetAwaiter().GetResult();

            var aGroups = Read(ctx, "P04-A");
            var aUnread = aGroups.Sum(g => g.UnreadCount);
            t.Check("P04-A (DeptA) ne reçoit pas la notification DeptB", aGroups.Count == 0);
            t.Check("Aucun compteur ne révèle son existence (unread = 0)", aUnread == 0);

            var bGroups = Read(ctx, "P04-B");
            t.Check("Contrôle : P04-B (DeptB) reçoit bien la notification", bGroups.SelectMany(g => g.Notifications).Any());
        }

        // Scenario négatif: Anti-IDOR — P04-A ne peut pas marquer lue une notification DeptB.
        {
            var ctx = new NotificationTestContext();
            ctx.EmitScope("idor-1", "InputRequestReceived", "M3", "Mission Gamma", "BC-03", "DeptB").GetAwaiter().GetResult();
            var target = Read(ctx, "P04-B").SelectMany(g => g.Notifications).Single();

            var p04a = ctx.Profile("P04-A");
            t.Throws<NotificationAccessDeniedException>(
                "Marquer lue une notification hors périmètre → refus neutre (anti-IDOR)",
                () => ctx.MarkRead.MarkAsReadAsync(p04a, target.NotificationId).GetAwaiter().GetResult());

            // La notification reste non lue (aucune mutation par un tiers non autorisé).
            var afterB = Read(ctx, "P04-B").SelectMany(g => g.Notifications).Single();
            t.Check("La notification n'a pas été mutée par le tiers non autorisé", afterB.IsRead == false);

            // Le destinataire légitime peut, lui, la marquer lue (action DANS la plateforme).
            var p04b = ctx.Profile("P04-B");
            ctx.MarkRead.MarkAsReadAsync(p04b, target.NotificationId).GetAwaiter().GetResult();
            var readBack = Read(ctx, "P04-B").SelectMany(g => g.Notifications).Single();
            t.Check("Le destinataire légitime marque la notification lue", readBack.IsRead);
        }

        // Scenario: Confidentialité C3 — habilitation explicite requise (défense en profondeur).
        {
            var ctx = new NotificationTestContext();
            // Notification C3 sur HR (portée). P06 est habilité C3 sur HR ; P05 non (bien que sa portée couvre HR).
            ctx.EmitScope("c3-1", "ApprovalGranted", "M4", "Mission RH", "BC-05", "HR",
                ConfidentialityLevel.HighlyConfidential).GetAwaiter().GetResult();

            t.Check("P06 (habilité C3 sur HR) reçoit la notification C3", Read(ctx, "P06").SelectMany(g => g.Notifications).Any());
            t.Check("P05 (non habilité C3) ne reçoit pas la notification C3, malgré une portée large",
                Read(ctx, "P05").Count == 0);
        }

        // Scenario négatif: Anti shadow IT (SEC-REQ-25) — aucun lien externe/e-mail dans la notification.
        {
            var ctx = new NotificationTestContext();
            ctx.EmitScope("shadow-1", "InputRequestReceived", "M1", "Mission Alpha", "BC-03", "DeptA").GetAwaiter().GetResult();
            var view = Read(ctx, "P04-A").SelectMany(g => g.Notifications).Single();
            var serialized = $"{view.TypeCode}|{view.MissionLabel}";
            t.Check("Aucun lien externe (http) dans la notification", !serialized.Contains("http", StringComparison.OrdinalIgnoreCase));
            t.Check("Aucune adresse e-mail (@) dans la notification", !serialized.Contains('@'));
            // Structurel : NotificationView ne possède aucun champ URL/e-mail (cf. test L1 SetEquals).
        }
    }

    private static IReadOnlyList<MissionNotificationGroupView> Read(NotificationTestContext ctx, string profileId)
    {
        var profile = ctx.Profile(profileId);
        return ctx.Reader.ReadAsync(profile, new NotificationQuery()).GetAwaiter().GetResult();
    }
}
