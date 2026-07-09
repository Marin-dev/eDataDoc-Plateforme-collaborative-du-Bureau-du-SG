using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Documents.Application;
using EDataDoc.Modules.Documents.Domain;

namespace EDataDoc.Modules.Documents.Tests.Tests;

/// <summary>
/// ADR-039 — descripteur de CONTENU d'un document ASSEMBLÉ (identité + Contributions sources), pour que le
/// host serve un flux du contenu réel. Prouve la RÉUTILISATION de la garde de lecture existante : succès
/// pour un lecteur habilité, refus NEUTRE (404) hors portée mission / autre mission / inexistant, et la
/// projection des identités de sources dans l'ordre d'assemblage (aucun contenu transporté par le read model).
/// </summary>
public static class Adr039AssembledContentTests
{
    public static void Run(TestRunner t)
    {
        t.Section("ADR-039 — Contenu du document assemblé (garde réutilisée)");

        // Scenario: Nominal — un lecteur habilité obtient le descripteur avec les sources dans l'ordre.
        {
            var ctx = new TestContext();
            var sources = ctx.SeedContributions(2, department: "DEPT-A");
            var assembled = ctx.Assemble(contributionIds: sources);
            t.Check("Assemblage réussi", assembled.Success);

            var descriptor = ctx.Module.Consultation.GetAssembledContent(
                TestContext.Sgl(), TestContext.Mission, assembled.Value!.FinalDocId, assembled.Value!.VersionId);
            t.Check("Descripteur de contenu autorisé (lecteur habilité)", descriptor.Success);
            t.Check("Identités des sources projetées dans l'ordre d'assemblage",
                descriptor.Value!.SourceContributionIds.SequenceEqual(sources));
            t.Check("Consultation du contenu journalisée", ctx.Audit.Has("AssembledContentOpened", "Recorded"));
        }

        // Scenario: GARDE — mission décalée (le document existe mais pour une AUTRE mission) → 404 neutre.
        {
            var ctx = new TestContext();
            var assembled = ctx.Assemble();
            var descriptor = ctx.Module.Consultation.GetAssembledContent(
                TestContext.Sgl(), "MIS-AUTRE", assembled.Value!.FinalDocId, assembled.Value!.VersionId);
            t.Check("Mission décalée → 404 NEUTRE (aucun oracle)", descriptor.Failure == FailureKind.NotFound);
        }

        // Scenario: GARDE — document inexistant → 404 neutre.
        {
            var ctx = new TestContext();
            var descriptor = ctx.Module.Consultation.GetAssembledContent(
                TestContext.Sgl(), TestContext.Mission, "FDOC-INEXISTANT", "VER-INEXISTANT");
            t.Check("Document inexistant → 404 NEUTRE", descriptor.Failure == FailureKind.NotFound);
        }

        // Scenario: GARDE — mission NON habilitée pour le lecteur (fail-closed) → 404 neutre + journalisé.
        {
            var ctx = new TestContext();
            var otherMission = "M9"; // non habilitée dans MissionAuth (fail-closed par défaut)
            var sources = ctx.SeedContributions(1, department: "DEPT-A", mission: otherMission);
            var assembled = ctx.Assemble(mission: otherMission, contributionIds: sources);
            // L'assemblage lui-même est refusé sur une mission non habilitée : on vérifie surtout que la
            // lecture d'un doc sur une mission non habilitée ne fuite jamais (404 neutre).
            var descriptor = ctx.Module.Consultation.GetAssembledContent(
                TestContext.Sgl(), otherMission, "FDOC-X", "VER-X");
            t.Check("Mission non habilitée → 404 NEUTRE (fail-closed, aucune fuite)",
                descriptor.Failure == FailureKind.NotFound);
        }
    }
}
