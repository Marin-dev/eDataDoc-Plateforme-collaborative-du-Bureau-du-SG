using Edatadoc.Access.Domain;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.Requests.Domain;

namespace EDataDoc.Modules.Requests.Tests.Tests;

/// <summary>US-036 — Suivre l'état des demandes et les retards.</summary>
public static class Us036TrackingTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-036 — Suivi des demandes et retards");

        // Scenario: Suivi nominal avec statuts dérivés (périmètre autorisé).
        {
            var ctx = new TestContext();
            ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A", "DEPT-B");
            var track = ctx.Module.Tracking.Track(TestContext.Coordinator());
            t.Check("Suivi réussi", track.Success);
            t.Check("Chaque Draft du périmètre listé (2)", track.Value!.Count == 2);
            t.Check("Statuts dérivés présents (Pending par défaut)",
                track.Value!.All(i => i.Status == DerivedDraftStatus.Pending));
            t.Check("Accès au suivi journalisé", ctx.Audit.Has("RequestTrackingViewed", "Recorded"));
        }

        // Scenario: Dérivation du statut « en retard » (Pending + échéance dépassée, horloge serveur).
        {
            var ctx = new TestContext();
            ctx.CreateRequest(TestContext.DataDoc(), ctx.Clock.UtcNow.AddDays(2), ConfidentialityLevel.PublicInternal, "DEPT-A");
            // L'horloge serveur avance au-delà de l'échéance (jamais l'horloge client).
            ctx.Clock.UtcNow = ctx.Clock.UtcNow.AddDays(5);
            var track = ctx.Module.Tracking.Track(TestContext.Coordinator());
            t.Check("Draft Pending après échéance → statut Overdue", track.Value!.Single().Status == DerivedDraftStatus.Overdue);
        }

        // Scenario: État Vide - aucune demande à suivre.
        {
            var ctx = new TestContext();
            var track = ctx.Module.Tracking.Track(TestContext.Coordinator());
            t.Check("Aucune demande → état Vide (liste vide)", track.Success && track.Value!.Count == 0);
        }

        // Scenario: État Erreur - échec de chargement.
        {
            var ctx = new TestContext();
            ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A");
            ctx.RequestStore.SimulateReadUnavailable = true;
            var track = ctx.Module.Tracking.Track(TestContext.Coordinator());
            t.Check("Lecture indisponible → état Erreur (réessayer)", track.Failure == FailureKind.Unavailable);
        }

        // Scenario: Abuse - une demande hors périmètre n'apparaît pas (filtrage serveur par droits).
        {
            var ctx = new TestContext();
            ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A", "DEPT-B");
            var scopedCoordinator = new AccessProfile("P05-A", Role.P05_Support,
                PermissionScope.ForDepartments(Department.Of("DEPT-A")));
            var track = ctx.Module.Tracking.Track(scopedCoordinator);
            t.Check("Seul le périmètre autorisé (DEPT-A) est visible", track.Value!.All(i => i.DepartmentCode == "DEPT-A"));
            t.Check("Aucune demande hors périmètre (DEPT-B)", track.Value!.All(i => i.DepartmentCode != "DEPT-B"));
        }

        // Scenario: Permission refusée - rôle non habilité au suivi (P04).
        {
            var ctx = new TestContext();
            var track = ctx.Module.Tracking.Track(TestContext.Contributor("DEPT-A"));
            t.Check("Rôle non DataDoc/Coordinator → refusé", track.Failure == FailureKind.Forbidden);
        }

        // Scenario (R-AUDIT-09) : progression « n reçus / N ciblés » par demande (périmètre autorisé).
        {
            var ctx = new TestContext();
            var created = ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A", "DEPT-B");
            var draftA = created.Value!.DraftFor(Department.Of("DEPT-A"))!.Id.Value;
            // DEPT-A soumet ; DEPT-B reste Pending → 1 reçu / 2 ciblés.
            ctx.Module.Contribution.Submit(TestContext.Contributor("DEPT-A"),
                new SubmitContributionCommand { DraftId = draftA, InlineContent = "contenu" });

            var track = ctx.Module.Tracking.Track(TestContext.Coordinator());
            t.Check("Chaque ligne porte Target = 2 (Departments ciblées)", track.Value!.All(i => i.Target == 2));
            t.Check("Chaque ligne porte Received = 1 (DEPT-A a répondu)", track.Value!.All(i => i.Received == 1));
        }

        // Scenario (R-AUDIT-09) : progression calculée SUR LE PÉRIMÈTRE autorisé (aucune fuite de cibles).
        {
            var ctx = new TestContext();
            ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A", "DEPT-B");
            var scoped = new AccessProfile("P05-A", Role.P05_Support,
                PermissionScope.ForDepartments(Department.Of("DEPT-A")));
            var track = ctx.Module.Tracking.Track(scoped);
            t.Check("Périmètre borné → Target = 1 (seule DEPT-A visible, pas de fuite de DEPT-B)",
                track.Value!.Single().Target == 1);
        }

        // Scenario (R-AUDIT-09) : filtre par mission — la mission de la demande la laisse visible.
        {
            var ctx = new TestContext();
            ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A");
            var match = ctx.Module.Tracking.Track(TestContext.Coordinator(), new TrackingFilter { MissionId = "MIS-001" });
            t.Check("Filtre mission correspondante → demande visible", match.Value!.Count == 1);
        }

        // Scenario (R-AUDIT-09, abuse) : filtre par une mission hors périmètre → aucune ligne (pas de contournement).
        {
            var ctx = new TestContext();
            ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A");
            var none = ctx.Module.Tracking.Track(TestContext.Coordinator(), new TrackingFilter { MissionId = "MIS-999-INEXISTANTE" });
            t.Check("Filtre mission hors périmètre → aucune demande", none.Success && none.Value!.Count == 0);
        }

        // Scenario (US-039 / R-COHSWEEP-01) : le suivi projette le verdict de révision de la contribution active.
        {
            var ctx = new TestContext();
            var created = ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A", "DEPT-B");
            var draftA = created.Value!.DraftFor(Department.Of("DEPT-A"))!.Id.Value;
            // DEPT-A soumet → sa contribution est PendingReview (non retenue) ; DEPT-B reste Pending (aucune contribution).
            ctx.Module.Contribution.Submit(TestContext.Contributor("DEPT-A"),
                new SubmitContributionCommand { DraftId = draftA, InlineContent = "contenu" });

            var beforeValidation = ctx.Module.Tracking.Track(TestContext.Coordinator());
            var lineABefore = beforeValidation.Value!.Single(i => i.DepartmentCode == "DEPT-A");
            var lineB = beforeValidation.Value!.Single(i => i.DepartmentCode == "DEPT-B");
            t.Check("Contribution soumise non validée → reviewStatus = PendingReview dans le suivi",
                lineABefore.ReviewStatus == ContributionReviewStatus.PendingReview);
            t.Check("Draft sans contribution matérialisée → reviewStatus null (aucune)",
                lineB.ReviewStatus is null);

            // Le DataDoc VALIDE la contribution (porte de révision #1, US-039).
            ctx.Module.Review.ValidateContribution(TestContext.DataDoc(), draftA);
            var afterValidation = ctx.Module.Tracking.Track(TestContext.Coordinator());
            t.Check("Après validation → reviewStatus = Validated dans le suivi (retenue pour l'assemblage)",
                afterValidation.Value!.Single(i => i.DepartmentCode == "DEPT-A").ReviewStatus == ContributionReviewStatus.Validated);
        }

        // --- « Relancer » (US-036 · action) : émission d'une relance plateforme sur un Draft Pending. ---

        // Scenario: Relance nominale d'un Draft encore Pending → notification échéance émise + journalisée.
        {
            var ctx = new TestContext();
            var created = ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A");
            var draftId = created.Value!.DraftFor(Department.Of("DEPT-A"))!.Id.Value;

            var result = ctx.Module.Lifecycle.SendReminder(TestContext.Coordinator(), draftId);
            t.Check("Relance réussie", result.Success);
            t.Check("Une notification « échéance approchante » est émise",
                ctx.NotificationPort.CountOf("RequestDeadlineApproaching") == 1);
            var emitted = ctx.NotificationPort.Emitted.Single(n => n.TypeCode == "RequestDeadlineApproaching");
            t.Check("Relance cloisonnée à la Department du Draft (aucun destinataire nominal)",
                emitted.OwnerDepartment?.Code == "DEPT-A" && emitted.RecipientProfileId is null);
            t.Check("Relance journalisée", ctx.Audit.Has("RequestReminderSent", "Recorded"));
        }

        // Scenario: Relances successives → notifications DISTINCTES (clé horodatée serveur, pas d'anti-doublon).
        {
            var ctx = new TestContext();
            var created = ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A");
            var draftId = created.Value!.DraftFor(Department.Of("DEPT-A"))!.Id.Value;

            ctx.Module.Lifecycle.SendReminder(TestContext.Coordinator(), draftId);
            ctx.Clock.UtcNow = ctx.Clock.UtcNow.AddMinutes(30); // le temps serveur avance entre deux relances
            ctx.Module.Lifecycle.SendReminder(TestContext.Coordinator(), draftId);
            t.Check("Deux relances → deux notifications distinctes",
                ctx.NotificationPort.CountOf("RequestDeadlineApproaching") == 2);
        }

        // Scenario: Relance impossible sur un Draft déjà soumis → conflit, aucune notification.
        {
            var ctx = new TestContext();
            var created = ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A");
            var draftId = created.Value!.DraftFor(Department.Of("DEPT-A"))!.Id.Value;
            ctx.Module.Contribution.Submit(TestContext.Contributor("DEPT-A"),
                new SubmitContributionCommand { DraftId = draftId, InlineContent = "contenu" });

            var result = ctx.Module.Lifecycle.SendReminder(TestContext.Coordinator(), draftId);
            t.Check("Draft soumis → relance en conflit (rien à relancer)", result.Failure == FailureKind.Conflict);
            t.Check("Aucune relance émise sur un Draft soumis",
                ctx.NotificationPort.CountOf("RequestDeadlineApproaching") == 0);
        }

        // Scenario: Cloisonnement - un coordinator borné à DEPT-A ne peut pas relancer un Draft DEPT-B (404 neutre).
        {
            var ctx = new TestContext();
            var created = ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A", "DEPT-B");
            var draftB = created.Value!.DraftFor(Department.Of("DEPT-B"))!.Id.Value;
            var scoped = new AccessProfile("P05-A", Role.P05_Support,
                PermissionScope.ForDepartments(Department.Of("DEPT-A")));

            var result = ctx.Module.Lifecycle.SendReminder(scoped, draftB);
            t.Check("Relance hors périmètre → 404 neutre (non-divulgation)", result.Failure == FailureKind.NotFound);
            t.Check("Aucune relance émise hors périmètre",
                ctx.NotificationPort.CountOf("RequestDeadlineApproaching") == 0);
        }

        // Scenario: Permission refusée - un contributeur (P04) ne peut pas relancer.
        {
            var ctx = new TestContext();
            var created = ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A");
            var draftId = created.Value!.DraftFor(Department.Of("DEPT-A"))!.Id.Value;

            var result = ctx.Module.Lifecycle.SendReminder(TestContext.Contributor("DEPT-A"), draftId);
            t.Check("Contributeur → 403 (relance réservée DataDoc/Coordinator)", result.Failure == FailureKind.Forbidden);
            t.Check("Refus journalisé", ctx.Audit.HasDenied("SendReminder"));
        }

        // Scenario: Draft inconnu → 404 neutre.
        {
            var ctx = new TestContext();
            var result = ctx.Module.Lifecycle.SendReminder(TestContext.Coordinator(), "DRAFT-INEXISTANT");
            t.Check("Draft inconnu → 404 neutre", result.Failure == FailureKind.NotFound);
        }
    }
}
