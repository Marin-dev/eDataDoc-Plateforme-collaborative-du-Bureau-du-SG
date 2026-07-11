using Edatadoc.Access.Domain;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.Requests.Domain;

namespace EDataDoc.Modules.Requests.Tests.Tests;

/// <summary>US-030 — Créer une demande d'inputs ciblée et guidée.</summary>
public static class Us030CreateTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-030 — Créer une demande d'inputs");

        // Scenario: Création nominale vers plusieurs Departments (R-INP-01/02).
        {
            var ctx = new TestContext();
            var result = ctx.CreateRequest(TestContext.DataDoc(), "FIN", "HR", "PROTO");

            t.Check("Création réussie (DataDoc autorisé)", result.Success);
            t.Check("Exactement 3 Drafts générés (un par Department)", result.Value!.Drafts.Count == 3);
            t.Check("Chaque Draft démarre en Pending",
                result.Value!.Drafts.All(d => d.Status == DraftStatus.Pending));
            t.Check("Un Draft par Department distincte", result.Value!.Drafts.Select(d => d.Department.Code).Distinct().Count() == 3);
            t.Check("Journalisation InputRequestIssued", ctx.Audit.Has("InputRequestIssued", "Recorded"));
            t.Check("Journalisation DraftDocumentCreated par Draft",
                ctx.Audit.Entries.Count(e => e.Event == "DraftDocumentCreated") == 3);
        }

        // Scenario: Dédup des Departments (pas de doublon, pas d'omission — R-INP-02).
        {
            var ctx = new TestContext();
            var result = ctx.CreateRequest(TestContext.DataDoc(), "FIN", "FIN", "HR");
            t.Check("Departments dupliquées → un seul Draft par Department", result.Value!.Drafts.Count == 2);
        }

        // Scenario: Erreur - champs obligatoires manquants + aucune Department (R-INP-01).
        {
            var ctx = new TestContext();
            var result = ctx.Module.Creation.Create(TestContext.DataDoc(), new CreateInputRequestCommand
            {
                Title = "  ",
                Deliverables = null,
                Topic = null,
                TargetDepartmentCodes = Array.Empty<string>(),
                SendBy = ctx.FutureDeadline,
            });
            t.Check("Création refusée si champs obligatoires manquants", !result.Success);
            t.Check("Échec de validation", result.Failure == FailureKind.Validation);
            t.Check("Aucune demande créée", ctx.RequestStore.Count == 0);
        }

        // Scenario: SendBy doit être future (invariant domaine).
        {
            var ctx = new TestContext();
            var result = ctx.CreateRequest(TestContext.DataDoc(), ctx.PastInstant, ConfidentialityLevel.PublicInternal, "FIN");
            t.Check("Échéance passée → refusée", !result.Success);
            t.Check("Erreur de champ SendBy", result.Field == "SendBy");
        }

        // Scenario: État Vide/guidé - champs optionnels absents acceptés (défauts intelligents côté UI).
        {
            var ctx = new TestContext();
            var result = ctx.Module.Creation.Create(TestContext.DataDoc(), new CreateInputRequestCommand
            {
                Title = "Note de contexte", Deliverables = "Contexte", Topic = "Sujet",
                Audience = null, TypeOfSpeech = null, Length = null, Comments = null,
                TargetDepartmentCodes = new[] { "FIN" }, SendBy = ctx.FutureDeadline,
            });
            t.Check("Champs optionnels absents → création acceptée", result.Success);
        }

        // Scenario: Abuse AB-08 - XSS stocké dans Comments neutralisé (SEC-REQ-19).
        {
            var ctx = new TestContext();
            var result = ctx.Module.Creation.Create(TestContext.DataDoc(), new CreateInputRequestCommand
            {
                Title = "Demande", Deliverables = "Note", Topic = "Sujet",
                Comments = "<script>alert('x')</script>",
                TargetDepartmentCodes = new[] { "FIN" }, SendBy = ctx.FutureDeadline,
            });
            t.Check("Création acceptée", result.Success);
            // Doctrine R-G5-01 / ADR-0001 : la valeur est stockée BRUTE/canonique (pas d'encodage au stockage,
            // sinon double-encodage à l'affichage React et corruption des documents Word/OpenXML).
            t.Check("La valeur est stockée brute (canonique, sans double-encodage)",
                result.Value!.Comments == "<script>alert('x')</script>");
            t.Check("Aucune entité HTML injectée au stockage", !result.Value!.Comments!.Contains("&lt;"));
            // PREUVE de l'échappement de sortie au sink de transport : System.Text.Json (encodeur par défaut,
            // HTML-safe) rend la charge inerte (< > & ' échappés en \uXXXX) — aucune balise active transmise.
            var jsonOut = System.Text.Json.JsonSerializer.Serialize(new { comments = result.Value!.Comments });
            t.Check("Sortie JSON : <script> échappé (inerte au transport)", !jsonOut.Contains("<script>"));
            t.Check("Sortie JSON : '<' encodé en \\u003c", jsonOut.IndexOf("u003c", System.StringComparison.OrdinalIgnoreCase) >= 0);
        }

        // Scenario: Permission refusée - utilisateur non DataDoc (P04) → 403 serveur.
        {
            var ctx = new TestContext();
            var result = ctx.CreateRequest(TestContext.Contributor("FIN"), "FIN");
            t.Check("Contributeur P04 → création refusée (garde serveur)", result.Failure == FailureKind.Forbidden);
            t.Check("Aucune demande créée", ctx.RequestStore.Count == 0);
            t.Check("Tentative journalisée", ctx.Audit.HasDenied("CreateRequest"));
        }

        // Scenario: État Erreur - service indisponible (saisie non perdue côté client).
        {
            var ctx = new TestContext();
            ctx.RequestStore.SimulateUnavailable = true;
            var result = ctx.CreateRequest(TestContext.DataDoc(), "FIN");
            t.Check("Service indisponible → état Erreur (reprise possible)", result.Failure == FailureKind.Unavailable);
        }

        // Scenario (R-AUDIT-09) : ENREGISTRER COMME BROUILLON — la demande reste au stade brouillon.
        {
            var ctx = new TestContext();
            var result = ctx.Module.Creation.SaveDraft(TestContext.DataDoc(), new CreateInputRequestCommand
            {
                Title = "Brouillon incomplet", Deliverables = null, Topic = null,
                TargetDepartmentCodes = new[] { "FIN" }, SendBy = ctx.FutureDeadline,
            });
            t.Check("Brouillon sauvegardé (DataDoc autorisé)", result.Success);
            t.Check("Un brouillon persisté", ctx.Module.RequestDrafts.All().Count == 1);
            t.Check("AUCUNE demande émise (pas d'InputRequest)", ctx.RequestStore.Count == 0);
            t.Check("AUCUNE notification émise (brouillon non envoyé)",
                ctx.NotificationPort.CountOf("InputRequestReceived") == 0);
            t.Check("AUCUN rattachement mission (brouillon non envoyé)", ctx.MissionLink.Count == 0);
            t.Check("Sauvegarde de brouillon journalisée (Unsent)", ctx.Audit.Has("InputRequestDraftSaved", "Recorded"));
        }

        // Scenario (R-AUDIT-09) : un brouillon PEUT être incomplet (invariants R-INP-01 non vérifiés au brouillon).
        {
            var ctx = new TestContext();
            var result = ctx.Module.Creation.SaveDraft(TestContext.DataDoc(), new CreateInputRequestCommand
            {
                Title = null, Deliverables = null, Topic = null,
                TargetDepartmentCodes = Array.Empty<string>(), SendBy = default,
            });
            t.Check("Brouillon vide accepté (pas de contrainte d'émission)", result.Success);
        }

        // Scenario (R-AUDIT-09, sécurité) : un non-DataDoc ne peut PAS sauvegarder un brouillon.
        {
            var ctx = new TestContext();
            var result = ctx.Module.Creation.SaveDraft(TestContext.Contributor("FIN"), new CreateInputRequestCommand
            {
                Title = "Tentative", Deliverables = "x", Topic = "y",
                TargetDepartmentCodes = new[] { "FIN" }, SendBy = ctx.FutureDeadline,
            });
            t.Check("Contributeur P04 → brouillon refusé (garde serveur)", result.Failure == FailureKind.Forbidden);
            t.Check("Aucun brouillon persisté", ctx.Module.RequestDrafts.All().Count == 0);
            t.Check("Tentative journalisée", ctx.Audit.HasDenied("SaveRequestDraft"));
        }

        // Scenario: Intégration BC-03 → BC-02 (T-050) — création AVEC MissionId → rattachement au workspace.
        // Le helper CreateRequest fixe MissionId = "MIS-001" ; on prouve qu'exactement UN rattachement est
        // émis, portant (MissionId de la demande, RequestId créé) — alimente le compteur « Demandes d'inputs »
        // de l'espace mission (US-021). La demande est SAUVEGARDÉE avant le rattachement (aucun orphelin).
        {
            var ctx = new TestContext();
            var result = ctx.CreateRequest(TestContext.DataDoc(), "FIN", "HR");
            t.Check("Création réussie", result.Success);
            t.Check("Un seul rattachement mission émis", ctx.MissionLink.Count == 1);
            t.Check("Rattachement porte le MissionId de la demande",
                ctx.MissionLink.Links[0].MissionId == "MIS-001");
            t.Check("Rattachement porte l'identité de la demande créée",
                ctx.MissionLink.Links[0].RequestId == result.Value!.Id.Value);
        }

        // Scenario: Intégration BC-03 → BC-02 (T-050) — création SANS mission (MissionId vide) → aucun update.
        // Une demande peut être créée hors contexte mission ; aucun rattachement de workspace ne doit alors
        // être émis (no-op gracieux, pas d'écriture BC-02 parasite).
        {
            var ctx = new TestContext();
            var result = ctx.Module.Creation.Create(TestContext.DataDoc(), new CreateInputRequestCommand
            {
                MissionId = null,
                Title = "Demande hors mission", Deliverables = "Note", Topic = "Sujet",
                TargetDepartmentCodes = new[] { "FIN" }, SendBy = ctx.FutureDeadline,
            });
            t.Check("Création réussie (demande sans mission autorisée)", result.Success);
            t.Check("Aucun rattachement mission émis (MissionId vide → aucun update)", ctx.MissionLink.Count == 0);
        }
    }
}
