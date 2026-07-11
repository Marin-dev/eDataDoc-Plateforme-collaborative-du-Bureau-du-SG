using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Documents.Application;
using EDataDoc.Modules.Documents.Domain;

namespace EDataDoc.Modules.Documents.Tests.Tests;

/// <summary>US-061 — Identifier sans ambiguïté la version faisant foi (consommateur SG : P01/P02).</summary>
public static class Us061VersionAuthorityTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-061 — Version faisant foi identifiée sans ambiguïté (SEC-REQ-22)");

        // Scenario: La version faisant foi est clairement identifiée (courante + signée → Source of Truth).
        {
            var ctx = new TestContext();
            var v1 = ctx.Assemble(); // C2 par défaut
            ctx.MarkSigned(v1.Value!.FinalDocId, v1.Value!.VersionId); // retour BC-05 (R-SGN-02)

            var open = ctx.Module.Consultation.OpenVersion(TestContext.Sgl(), v1.Value!.FinalDocId, v1.Value!.VersionId);
            t.Check("Lecture SG réussie", open.Success);
            t.Check("Badge = Version faisant foi (Source of Truth)", open.Value!.Badge == SourceOfTruthBadgeState.SourceOfTruth);
            t.Check("Calcul serveur : version courante", open.Value!.IsCurrentSourceOfTruth && open.Value!.IsSigned);
        }

        // Scenario: Une version non courante n'est jamais présentée comme finale (abuse - lien direct).
        {
            var ctx = new TestContext();
            var v1 = ctx.Assemble();
            var v2 = ctx.Assemble(contributionIds: ctx.SeedContributions(1, department: "DEPT-Y")); // supersède v1

            var open = ctx.Module.Consultation.OpenVersion(TestContext.Sgl(), v1.Value!.FinalDocId, v1.Value!.VersionId);
            t.Check("v1 (supersédée) ouverte", open.Success);
            t.Check("v1 marquée « non courante » (Superseded)", open.Value!.Badge == SourceOfTruthBadgeState.Superseded);
            t.Check("Aucun badge « Version faisant foi » sur v1", open.Value!.Badge != SourceOfTruthBadgeState.SourceOfTruth);
            t.Check("Ouverture d'une version non courante journalisée", ctx.Audit.Has("NonCurrentVersionOpened", "Recorded"));
        }

        // Scenario: Version non signée non présentée comme finale.
        {
            var ctx = new TestContext();
            var v1 = ctx.Assemble(); // non signée
            var open = ctx.Module.Consultation.OpenVersion(TestContext.Sgm(), v1.Value!.FinalDocId, v1.Value!.VersionId);
            t.Check("Version courante non signée → PendingApproval (pas Source of Truth)",
                open.Value!.Badge == SourceOfTruthBadgeState.PendingApproval);
        }

        // Scenario: Etat Vide - aucune version faisant foi publiée.
        {
            var ctx = new TestContext();
            var current = ctx.Module.Consultation.GetCurrentForKey(
                TestContext.Sgl(), "MIS-EMPTY", DocumentType.Speech, Grouping.ByType);
            t.Check("Aucun document → état Vide (aucun badge)", current.Failure == FailureKind.NotFound);
        }

        // Scenario: Etat Erreur - statut non déterminable côté serveur.
        {
            var ctx = new TestContext();
            var v1 = ctx.Assemble();
            ctx.Store.SimulateReadUnavailable = true;
            var open = ctx.Module.Consultation.OpenVersion(TestContext.Sgl(), v1.Value!.FinalDocId, v1.Value!.VersionId);
            t.Check("Statut indéterminable → Erreur (aucune version présentée par défaut)", open.Failure == FailureKind.Unavailable);
        }

        // Scenario: Permission refusée - contenu C3 sans habilitation → accès refusé sans révéler l'existence.
        {
            var ctx = new TestContext();
            var c3 = ctx.SeedContributions(1, classification: ConfidentialityLevel.HighlyConfidential, department: "FIN");
            var doc = ctx.Assemble(type: DocumentType.KeyIssues, contributionIds: c3);

            // P01 n'est PAS habilité au C3 (ACL BC-08) → refus neutre.
            var denied = ctx.Module.Consultation.OpenVersion(TestContext.Sgl(), doc.Value!.FinalDocId, doc.Value!.VersionId);
            t.Check("C3 sans habilitation → refus neutre (NotFound, sans révéler l'existence)", denied.Failure == FailureKind.NotFound);
            t.Check("Refus journalisé", ctx.Audit.HasDenied("ReadDocument"));

            // P06 habilité C3 sur FIN (ACL BC-08) → lecture autorisée.
            ctx.Confidentiality.Grant(new ConfidentialityEntitlement(Role.P06_MissionHRFinance, Department.Of("FIN"), ConfidentialityLevel.HighlyConfidential));
            var allowed = ctx.Module.Consultation.OpenVersion(TestContext.MissionHrFinance(), doc.Value!.FinalDocId, doc.Value!.VersionId);
            t.Check("P06 habilité C3 → lecture autorisée", allowed.Success);
        }
    }
}
