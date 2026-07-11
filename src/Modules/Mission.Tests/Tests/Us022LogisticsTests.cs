using Edatadoc.Access.Domain;
using EDataDoc.Modules.Mission.Application;
using EDataDoc.Modules.Mission.Domain;

namespace EDataDoc.Modules.Mission.Tests.Tests;

/// <summary>US-022 — Rattacher des éléments de logistique à une mission (cloisonnement RH/Finance/protocole).</summary>
public static class Us022LogisticsTests
{
    private const long OneMb = 1024 * 1024;

    private static AttachLogisticsCommand Receipt(string missionId, LogisticsDomain domain, string? file = "note.pdf", long size = OneMb) =>
        new()
        {
            MissionId = missionId,
            Type = LogisticsType.Receipt,
            Domain = domain,
            Label = "Justificatif",
            RequestedClassification = ConfidentialityLevel.PublicInternal,
            FileName = file,
            FileSizeBytes = size,
        };

    public static void Run(TestRunner t)
    {
        t.Section("US-022 — Rattacher des éléments de logistique");

        // Scenario: Rattachement nominal d'un justificatif (P06 habilité domaine) — hérite de la classification du domaine.
        {
            var ctx = new TestContext();
            var p06 = TestContext.Profile(Role.P06_MissionHRFinance);
            ctx.DomainPolicy.Entitle(Role.P06_MissionHRFinance, LogisticsDomain.HR);
            ctx.SeedWorkspace("MIS-10", "ENG-10", ConfidentialityLevel.Confidential, MissionLifecycleStatus.InPreparation);

            var result = ctx.Module.Logistics.Attach(p06, Receipt("MIS-10", LogisticsDomain.HR));

            t.Check("LogisticsItem rattaché à la mission", result.Success);
            t.Check("Hérite de la classification C3 imposée par son domaine (R-ACC-04)",
                result.Value!.Classification == ConfidentialityLevel.HighlyConfidential);
            t.Check("Ajout d'un matériau C3 journalisé (qui, quand, domaine)", ctx.Audit.Has("LogisticsItemAttached", "Recorded"));
        }

        // Scenario: La classification ne peut être abaissée sous le plancher du domaine (invariant).
        {
            var ctx = new TestContext();
            var p06 = TestContext.Profile(Role.P06_MissionHRFinance);
            ctx.DomainPolicy.Entitle(Role.P06_MissionHRFinance, LogisticsDomain.Finance);
            ctx.SeedWorkspace("MIS-11", "ENG-11", ConfidentialityLevel.PublicInternal, MissionLifecycleStatus.InPreparation);

            var cmd = Receipt("MIS-11", LogisticsDomain.Finance);
            var result = ctx.Module.Logistics.Attach(p06, cmd);

            t.Check("Demande PublicInternal sur domaine Finance → relevée à C3", result.Value!.Classification == ConfidentialityLevel.HighlyConfidential);
        }

        // Scenario: Abuse - accès inter-domaines à un matériau C3 (SEC-REQ-07).
        {
            var ctx = new TestContext();
            var p06 = TestContext.Profile(Role.P06_MissionHRFinance);
            var p05 = TestContext.Profile(Role.P05_Support);
            ctx.DomainPolicy.Entitle(Role.P06_MissionHRFinance, LogisticsDomain.HR);
            ctx.SeedWorkspace("MIS-12", "ENG-12", ConfidentialityLevel.Confidential, MissionLifecycleStatus.InPreparation);

            var attached = ctx.Module.Logistics.Attach(p06, Receipt("MIS-12", LogisticsDomain.HR));
            var itemId = attached.Value!.LogisticsItemId;

            // P05 (non habilité sur le domaine RH) tente d'ouvrir le matériau C3.
            var open = ctx.Module.Logistics.OpenItem(p05, "MIS-12", itemId);
            t.Check("Accès inter-domaines refusé côté serveur", open.Failure == FailureKind.NotFound);
            t.Check("Matériau non rendu (NotFound neutre, pas grisé)", open.Value is null);
            t.Check("Tentative journalisée", ctx.Audit.HasSecurityEvent("CrossDomainAccess"));

            // Dans la vue de l'espace, le matériau C3 hors périmètre de P05 n'est PAS matérialisé.
            var view = ctx.Module.Workspace.GetWorkspace(p05, "MIS-12");
            t.Check("Le matériau C3 est filtré de la vue de P05 (non rendu)", view.Value!.Logistics.Count == 0);

            // Le rôle habilité (P06 sur RH), lui, ouvre et le matériau apparaît (contrôle positif).
            var openOk = ctx.Module.Logistics.OpenItem(p06, "MIS-12", itemId);
            t.Check("Rôle habilité (P06/RH) accède au matériau", openOk.Success);
            t.Check("Consultation C3 journalisée", ctx.Audit.Has("LogisticsItemConsulted", "Permitted"));
        }

        // Scenario: Upload borné en taille (SEC-REQ-27).
        {
            var ctx = new TestContext();
            var p06 = TestContext.Profile(Role.P06_MissionHRFinance);
            ctx.DomainPolicy.Entitle(Role.P06_MissionHRFinance, LogisticsDomain.HR);
            ctx.SeedWorkspace("MIS-13", "ENG-13", ConfidentialityLevel.Confidential, MissionLifecycleStatus.InPreparation);

            var oversize = Receipt("MIS-13", LogisticsDomain.HR, "gros.pdf", size: LogisticsFilePolicy.DefaultMaxBytes + 1);
            var result = ctx.Module.Logistics.Attach(p06, oversize);

            t.Check("Upload au-delà de la taille max rejeté", result.Failure == FailureKind.Validation && result.Field == "file");
            t.Check("Rejet d'upload journalisé", ctx.Audit.Has("LogisticsUploadRejected", "Denied"));
        }

        // Scenario: Validation du type de fichier (type non autorisé refusé côté serveur).
        {
            var ctx = new TestContext();
            var p06 = TestContext.Profile(Role.P06_MissionHRFinance);
            ctx.DomainPolicy.Entitle(Role.P06_MissionHRFinance, LogisticsDomain.HR);
            ctx.SeedWorkspace("MIS-14", "ENG-14", ConfidentialityLevel.Confidential, MissionLifecycleStatus.InPreparation);

            var badType = Receipt("MIS-14", LogisticsDomain.HR, "malware.exe");
            var result = ctx.Module.Logistics.Attach(p06, badType);

            t.Check("Type de fichier non autorisé refusé (message de validation)", result.Failure == FailureKind.Validation && result.Field == "file");
        }

        // Scenario: Abuse - rôle non habilité (P03/orchestrateur) tente de rattacher de la logistique.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.SeedWorkspace("MIS-15", "ENG-15", ConfidentialityLevel.PublicInternal, MissionLifecycleStatus.InPreparation);

            var result = ctx.Module.Logistics.Attach(p03, Receipt("MIS-15", LogisticsDomain.General, "prog.pdf"));

            t.Check("Rôle non habilité à la logistique → refus serveur", result.Failure == FailureKind.Forbidden);
            t.Check("Tentative journalisée", ctx.Audit.HasSecurityEvent("UnauthorizedLogisticsAttach"));
        }

        // Scenario: État Vide (aucun élément de logistique visible).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.SeedWorkspace("MIS-16", "ENG-16", ConfidentialityLevel.PublicInternal, MissionLifecycleStatus.InPreparation);

            var view = ctx.Module.Workspace.GetWorkspace(p03, "MIS-16");
            t.Check("État Vide : aucun élément de logistique", view.Value!.Logistics.Count == 0);
        }

        // Scenario: État Erreur d'upload (service de stockage indisponible).
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            ctx.SeedWorkspace("MIS-17", "ENG-17", ConfidentialityLevel.PublicInternal, MissionLifecycleStatus.InPreparation);
            ctx.Store.SimulateUnavailable = true;

            var result = ctx.Module.Logistics.Attach(p05, Receipt("MIS-17", LogisticsDomain.General, "prog.pdf"));

            t.Check("Stockage indisponible → état Erreur (reprise)", result.Failure == FailureKind.Unavailable);
        }
    }
}
