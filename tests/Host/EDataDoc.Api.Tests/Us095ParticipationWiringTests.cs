using Edatadoc.Access;
using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using Edatadoc.Access.Infrastructure;
using EDataDoc.Api.Adapters;
using EDataDoc.Api.Options;
using EDataDoc.Modules.Audit.Domain;
using EDataDoc.Modules.Planning;
using EDataDoc.Modules.Planning.Application;
using EDataDoc.Modules.Planning.Domain;
using EDataDoc.Modules.Planning.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EDataDoc.Api.Tests;

/// <summary>
/// US-095 / ADR-036 — Prouve, sur le CÂBLAGE RÉEL du host (DI composée comme <c>Program.cs</c> en
/// NonProduction : <see cref="AccessModule"/> + <see cref="PlanningModule"/> + le sink d'audit unique
/// <see cref="HostAuditSink"/>), que la surface entrante Request Calendar est réellement branchée :
/// soumission (P04/P06) → Pending, décision (P02/P05) → Approved, cloisonnement Direction (R-PRQ-04) →
/// 404 neutre inter-Department, file entrante réservée au décideur. Verrouille aussi que les deux codes
/// d'audit émis par les services sont bien dans le catalogue FERMÉ BC-10 (sinon ils seraient perdus).
/// </summary>
public sealed class Us095ParticipationWiringTests
{
    [Fact]
    public void Participation_surface_is_wired_submit_decide_and_cloisonnement()
    {
        using var sp = BuildContainer();
        var access = sp.GetRequiredService<AccessModule>();
        var planning = sp.GetRequiredService<PlanningModule>();

        Assert.True(access.Profiles.TryGet("P04-FIN", out var p04Finance)); // portée Finance
        Assert.True(access.Profiles.TryGet("P04-A", out var p04DeptA));     // portée DeptA (autre Direction)
        Assert.True(access.Profiles.TryGet("P02", out var p02));

        // Soumission (P04 Finance) → Pending, Direction résolue serveur.
        var submitted = planning.ParticipationSubmission.Submit(p04Finance, new SubmitParticipationRequestCommand
        {
            Subject = "Participation du SG — Forum économique",
            Justification = "La Direction Finance sollicite la participation du SG.",
            TargetReference = "Forum économique régional",
        });
        Assert.True(submitted.Success);
        Assert.Equal(DecisionStatus.Pending, submitted.Value!.Status);
        var id = submitted.Value!.Id.Value;

        // Cloisonnement (R-PRQ-04) : une AUTRE Direction (DeptA) ne consulte pas la demande de Finance.
        Assert.Equal(FailureKind.NotFound, planning.ParticipationReader.Detail(p04DeptA, id).Failure);

        // File entrante : réservée au décideur ; un demandeur est refusé (403).
        Assert.Equal(FailureKind.Forbidden, planning.ParticipationReader.Incoming(p04Finance).Failure);
        var incoming = planning.ParticipationReader.Incoming(p02);
        Assert.True(incoming.Success);
        Assert.Contains(incoming.Value!, i => i.ParticipationRequestId == id && i.RequestingDepartment == "Finance");

        // Décision (P02) → Approved ; la Direction demandeuse lit ensuite le commentaire (transparence O1).
        var decided = planning.ParticipationDecisions.Decide(p02, new RecordParticipationDecisionCommand
        {
            ParticipationRequestId = id,
            Action = DecisionAction.Approve,
            Comment = "Participation confirmée.",
        });
        Assert.True(decided.Success);
        Assert.Equal(DecisionStatus.Approved, decided.Value!.Status);

        var detail = planning.ParticipationReader.Detail(p04Finance, id);
        Assert.True(detail.Success);
        Assert.Equal("Participation confirmée.", detail.Value!.Decision.Comment);

        // Verrou catalogue d'audit BC-10 (codes émis par les services) : présents dans l'ensemble FERMÉ.
        Assert.Equal("ParticipationRequestSubmitted", AuditEventType.FromCode("ParticipationRequestSubmitted").Code);
        Assert.Equal("ParticipationDecisionRecorded", AuditEventType.FromCode("ParticipationDecisionRecorded").Code);
    }

    /// <summary>Conteneur minimal reproduisant le câblage réel du host (NonProduction) pour BC-08 + BC-01 + audit.</summary>
    private static ServiceProvider BuildContainer()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        Assert.True(services.AddAuditPersistence(new PersistenceOptions { Provider = "InMemory" }));
        services.AddSingleton<ISystemEnvironment>(new FixedNonProductionEnvironment());

        // Sink d'audit unique réel (comme Program.cs) — les services BC-01 y écrivent (best-effort).
        services.AddSingleton<HostAuditSink>();
        services.AddSingleton<IAccessAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
        services.AddSingleton<EDataDoc.Modules.Planning.Application.IPlanningAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
        services.AddSingleton<EDataDoc.Modules.Audit.Application.Ports.IAuditReadAuthorization, HostAuditReadAuthorization>();

        services.AddAccessModule(registerSimulatedLogin: true);
        services.AddPlanningModule();

        var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        provider.EnsureAuditSchemaCreated();
        return provider;
    }

    private sealed class FixedNonProductionEnvironment : ISystemEnvironment
    {
        public EnvironmentKind Resolve() => EnvironmentKind.NonProduction;
    }
}
