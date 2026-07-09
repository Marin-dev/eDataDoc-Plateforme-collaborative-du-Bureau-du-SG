using Edatadoc.Access;
using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using Edatadoc.Access.Infrastructure;
using EDataDoc.Api.Adapters;
using EDataDoc.Api.Options;
using EDataDoc.Modules.Documents;
using EDataDoc.Modules.Documents.Application;
using EDataDoc.Modules.Documents.Domain;
using EDataDoc.Modules.Documents.Infrastructure;
using EDataDoc.Modules.Knowledge;
using EDataDoc.Modules.Knowledge.Application;
using EDataDoc.Modules.Knowledge.Domain;
using EDataDoc.Modules.Knowledge.Infrastructure;
using EDataDoc.Modules.Mission;
using EDataDoc.Modules.Mission.Application;
using EDataDoc.Modules.Mission.Infrastructure;
using EDataDoc.Modules.Notifications.Infrastructure;
using EDataDoc.Modules.Planning.Infrastructure;
using EDataDoc.Modules.Requests;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.Requests.Infrastructure;
using EDataDoc.Modules.Search.Infrastructure;
using EDataDoc.Modules.SignOff.Application.Ports;
using EDataDoc.Modules.SignOff.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using DocumentsMissionRef = EDataDoc.Modules.Documents.Domain.MissionRef;
using KnowledgeDomain = EDataDoc.Modules.Knowledge.Domain;

namespace EDataDoc.Api.Tests;

/// <summary>
/// US-082 (point 2 du feedback utilisateur, ADR-040) — Prouve, sur le CHEMIN VIF câblé comme <c>Program.cs</c>,
/// que la réutilisation d'un contenu du Knowledge Centre (BC-06) INSÈRE réellement ce contenu dans la mission
/// cible (BC-02) : il devient un CANDIDAT d'assemblage sélectionnable (BC-04, US-041), avec provenance persistée,
/// et le compteur de réutilisation K8 reste atomique. Reproduit les prises inter-BC RÉELLES
/// (<see cref="HostReuseTargetGateway"/> + <see cref="HostContributionCatalog"/> + <see cref="ReusedContentStore"/>).
///
/// Avant ce correctif, <c>AttachReusedContent</c> ne faisait que vérifier une allow-list et renvoyer un bool :
/// aucune persistance, aucune insertion, aucun candidat en aval. Ce test échouerait avec l'ancien seam.
/// </summary>
public sealed class Us082ReuseInsertionWiringTests
{
    private const string TargetMission = "MIS-82-REAL";   // mission cible éditable (allow-list réemploi)
    private const string EntryId = "KCE-82-REF";          // entrée Knowledge Centre réutilisée (référence C0/C1)

    [Fact]
    public void Reusing_a_knowledge_entry_inserts_a_selectable_assembly_candidate_with_provenance()
    {
        using var sp = BuildContainer(TargetMission);
        var access = sp.GetRequiredService<AccessModule>();
        var knowledge = sp.GetRequiredService<KnowledgeModule>();
        var catalog = sp.GetRequiredService<IContributionCatalog>();
        var store = sp.GetRequiredService<ReusedContentStore>();

        Assert.True(access.Profiles.TryGet("P03", out var p03)); // pivot DataDoc, seul habilité au réemploi

        // BC-06 : une entrée curée réutilisable (référence Public/Internal, transverse) dans le catalogue.
        knowledge.Catalog.Save(KnowledgeCentreEntry.Create(
            KnowledgeDomain.EntryId.Of(EntryId), KnowledgeCategory.Reference,
            "Référence — Protocole diplomatique", department: null, ConfidentialityLevel.PublicInternal));

        // Avant réutilisation : AUCUN candidat d'assemblage réutilisé pour la mission cible.
        Assert.Empty(catalog.ForMission(DocumentsMissionRef.Of(TargetMission)));

        // CHEMIN VIF — réutilisation via le service applicatif RÉEL (ContentReuseService), câblé au host.
        var reuse = knowledge.Reuse.Reuse(p03, new ReuseContentCommand { EntryId = EntryId, TargetMissionId = TargetMission });
        Assert.True(reuse.Success);
        Assert.Equal(1, reuse.Value!.NewReuseCount);                      // K8 incrémenté (réutilisation aboutie)

        // Provenance PERSISTÉE (BC-02 ← BC-06) : le lien réutilisé porte l'identité de l'entrée source.
        Assert.True(store.TryGet(TargetMission, EntryId, out var link));
        Assert.Equal(EntryId, link.SourceEntryId);
        Assert.Contains($"reusedFrom={EntryId}", link.ContentRef);

        // INSERTION RÉELLE en aval : le contenu réutilisé est un candidat d'assemblage SÉLECTIONNABLE de la mission.
        var candidates = catalog.ForMission(DocumentsMissionRef.Of(TargetMission));
        var candidate = Assert.Single(candidates);
        Assert.True(candidate.Submitted && candidate.SelectableForAssembly); // R-CON-03 : consommable
        Assert.Equal("Référence — Protocole diplomatique", candidate.DeliverableLabel);

        // Résolution par identité (revalidation R-CON-03 à l'assemblage US-041) du candidat réutilisé.
        Assert.True(catalog.TryGet(candidate.Id, out var resolved));
        Assert.Equal(candidate.ContentRef, resolved.ContentRef);
    }

    [Fact]
    public void Reused_content_candidate_carries_the_real_body_text_not_just_the_title()
    {
        // E5 (T-E5-KNOWLEDGE-CONTENT-READ) — l'entrée source porte un CORPS texte réel ; après réutilisation, le
        // candidat d'assemblage réutilisé expose ce VRAI TEXTE (ContentRef = body), pas seulement le titre.
        using var sp = BuildContainer(TargetMission);
        var access = sp.GetRequiredService<AccessModule>();
        var knowledge = sp.GetRequiredService<KnowledgeModule>();
        var catalog = sp.GetRequiredService<IContributionCatalog>();
        var store = sp.GetRequiredService<ReusedContentStore>();

        Assert.True(access.Profiles.TryGet("P03", out var p03));

        const string body = "Rappel des usages : ordre de préséance, formules d'adresse et gestion des délégations.";
        knowledge.Catalog.Save(KnowledgeCentreEntry.Create(
            KnowledgeDomain.EntryId.Of(EntryId), KnowledgeCategory.Reference,
            "Référence — Protocole diplomatique", department: null, ConfidentialityLevel.PublicInternal,
            body: body));

        Assert.True(knowledge.Reuse.Reuse(p03, new ReuseContentCommand { EntryId = EntryId, TargetMissionId = TargetMission }).Success);

        // Le lien réutilisé PERSISTE le corps réel (propagation BC-06 → BC-02).
        Assert.True(store.TryGet(TargetMission, EntryId, out var link));
        Assert.Equal(body, link.Body);

        // Le candidat d'assemblage réutilisé porte le VRAI TEXTE (ContentRef = body), pas seulement le titre.
        var candidate = Assert.Single(catalog.ForMission(DocumentsMissionRef.Of(TargetMission)));
        Assert.Equal(body, candidate.ContentRef);
        Assert.Equal("Référence — Protocole diplomatique", candidate.DeliverableLabel);
        Assert.NotEqual(candidate.ContentRef, candidate.DeliverableLabel); // le contenu ≠ le titre
    }

    [Fact]
    public void Reused_content_is_assemblable_into_a_final_document_end_to_end()
    {
        using var sp = BuildContainer(TargetMission);
        var access = sp.GetRequiredService<AccessModule>();
        var knowledge = sp.GetRequiredService<KnowledgeModule>();
        var documents = sp.GetRequiredService<DocumentsModule>();
        var catalog = sp.GetRequiredService<IContributionCatalog>();

        Assert.True(access.Profiles.TryGet("P03", out var p03));

        knowledge.Catalog.Save(KnowledgeCentreEntry.Create(
            KnowledgeDomain.EntryId.Of(EntryId), KnowledgeCategory.Template,
            "Modèle — Note de briefing", department: null, ConfidentialityLevel.PublicInternal));

        Assert.True(knowledge.Reuse.Reuse(p03, new ReuseContentCommand { EntryId = EntryId, TargetMissionId = TargetMission }).Success);

        var candidate = Assert.Single(catalog.ForMission(DocumentsMissionRef.Of(TargetMission)));

        // Assemblage RÉEL (US-041) à partir du SEUL contenu réutilisé → produit une version faisant foi.
        var assembled = documents.Assembly.Assemble(p03, new AssembleDocumentCommand
        {
            MissionId = TargetMission,
            DocumentType = DocumentType.BriefingNote,
            ContributionIds = new[] { candidate.Id.Value },
        });

        Assert.True(assembled.Success);
        Assert.True(assembled.Value!.IsCurrentSourceOfTruth);
    }

    [Fact]
    public void Reuse_to_a_non_editable_target_inserts_nothing_and_leaves_counter_untouched()
    {
        using var sp = BuildContainer(TargetMission);
        var access = sp.GetRequiredService<AccessModule>();
        var knowledge = sp.GetRequiredService<KnowledgeModule>();
        var catalog = sp.GetRequiredService<IContributionCatalog>();
        var store = sp.GetRequiredService<ReusedContentStore>();

        Assert.True(access.Profiles.TryGet("P03", out var p03));

        knowledge.Catalog.Save(KnowledgeCentreEntry.Create(
            KnowledgeDomain.EntryId.Of(EntryId), KnowledgeCategory.Reference,
            "Référence", department: null, ConfidentialityLevel.PublicInternal));

        // Cible HORS allow-list éditable → refus neutre, AUCUNE insertion, compteur inchangé (fail-closed).
        var result = knowledge.Reuse.Reuse(p03, new ReuseContentCommand
        {
            EntryId = EntryId,
            TargetMissionId = "MIS-NOT-EDITABLE",
        });

        Assert.False(result.Success);
        Assert.Equal(EDataDoc.Modules.Knowledge.Application.FailureKind.Forbidden, result.Failure);
        Assert.Empty(store.All());
        Assert.Empty(catalog.ForMission(DocumentsMissionRef.Of("MIS-NOT-EDITABLE")));
        Assert.True(knowledge.Catalog.TryGet(KnowledgeDomain.EntryId.Of(EntryId), out var entry));
        Assert.Equal(0, entry.ReuseCount);
    }

    [Fact]
    public void Reuse_by_non_pivot_role_is_refused_and_inserts_nothing()
    {
        using var sp = BuildContainer(TargetMission);
        var access = sp.GetRequiredService<AccessModule>();
        var knowledge = sp.GetRequiredService<KnowledgeModule>();
        var store = sp.GetRequiredService<ReusedContentStore>();

        // P05 (Support) n'est pas le pivot P03 : le réemploi est refusé EN AMONT (rien n'est inséré).
        Assert.True(access.Profiles.TryGet("P05", out var p05));

        knowledge.Catalog.Save(KnowledgeCentreEntry.Create(
            KnowledgeDomain.EntryId.Of(EntryId), KnowledgeCategory.Reference,
            "Référence", department: null, ConfidentialityLevel.PublicInternal));

        var result = knowledge.Reuse.Reuse(p05, new ReuseContentCommand { EntryId = EntryId, TargetMissionId = TargetMission });

        Assert.False(result.Success);
        Assert.Equal(EDataDoc.Modules.Knowledge.Application.FailureKind.Forbidden, result.Failure);
        Assert.Empty(store.All());
    }

    [Fact]
    public void Reuse_of_a_confidential_entry_beyond_scope_is_refused_and_inserts_nothing()
    {
        // Le pivot P03 (portée transverse) tente de réutiliser un contenu C3 cloisonné Finance : la garde de
        // VISIBILITÉ de la source (cloisonnement R-SRC-02, HostKnowledgeAccessPolicy réel) refuse — aucune insertion.
        using var sp = BuildContainer(TargetMission, realKnowledgeCloisonnement: true);
        var access = sp.GetRequiredService<AccessModule>();
        var knowledge = sp.GetRequiredService<KnowledgeModule>();
        var store = sp.GetRequiredService<ReusedContentStore>();

        Assert.True(access.Profiles.TryGet("P03", out var p03)); // non habilité C3 Finance par l'ACL

        knowledge.Catalog.Save(KnowledgeCentreEntry.Create(
            KnowledgeDomain.EntryId.Of("KCE-82-FIN"), KnowledgeCategory.KeyCorporateDocument,
            "Dossier Finance — annexe sensible", Department.Of("Finance"), ConfidentialityLevel.HighlyConfidential));

        var result = knowledge.Reuse.Reuse(p03, new ReuseContentCommand
        {
            EntryId = "KCE-82-FIN",
            TargetMissionId = TargetMission,
        });

        Assert.False(result.Success);
        Assert.Equal(EDataDoc.Modules.Knowledge.Application.FailureKind.Forbidden, result.Failure);
        Assert.Empty(store.All());                                        // cloisonnement respecté : rien d'inséré
    }

    /// <summary>
    /// Conteneur reproduisant le câblage réel de <c>Program.cs</c> (NonProduction) pour la réutilisation :
    /// <see cref="ReusedContentStore"/> partagé, <see cref="HostReuseTargetGateway"/> réel (allow-list
    /// <paramref name="editableMission"/> + résolution paresseuse du catalogue BC-06), <see cref="HostContributionCatalog"/>
    /// réel projetant les contenus réutilisés, et mission cible habilitée BC-04 (assemblage).
    /// </summary>
    private static ServiceProvider BuildContainer(string editableMission, bool realKnowledgeCloisonnement = false)
    {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddAuditPersistence(new PersistenceOptions { Provider = "InMemory" });
        services.AddSingleton<ISystemEnvironment>(new FixedNonProductionEnvironment());

        services.AddSingleton<HostAuditSink>();
        services.AddSingleton<IAccessAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
        services.AddSingleton<IMissionAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
        services.AddSingleton<IRequestsAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
        services.AddSingleton<IDocumentsAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
        services.AddSingleton<EDataDoc.Modules.Planning.Application.IPlanningAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
        services.AddSingleton<IKnowledgeAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
        services.AddSingleton<EDataDoc.Modules.Search.Application.Ports.ISearchAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
        services.AddSingleton<ISignOffAuditSink>(sp => sp.GetRequiredService<HostAuditSink>());
        services.AddSingleton<EDataDoc.Modules.Audit.Application.Ports.IAuditReadAuthorization, HostAuditReadAuthorization>();

        // Prises inter-BC (comme Program), mission de test habilitée BC-04 + BC-02.
        services.AddSingleton<IDomainConfidentialityPolicy, HostDomainConfidentialityPolicy>();
        services.AddSingleton(new HostMissionAccessPolicy(new[] { editableMission }));
        services.AddSingleton<EDataDoc.Modules.Mission.Application.IMissionAccessPolicy>(sp => sp.GetRequiredService<HostMissionAccessPolicy>());
        services.AddSingleton<EDataDoc.Modules.Knowledge.Application.IMissionAccessPolicy>(sp => sp.GetRequiredService<HostMissionAccessPolicy>());
        services.AddSingleton<IMissionAuthorization>(new HostDocumentsMissionAuthorization(new[] { editableMission }));

        services.AddSingleton<IEngagementStateProvider, SeamEngagementStateProvider>();
        services.AddSingleton<IFinalDocumentPreviewProvider, SeamFinalDocumentPreviewProvider>();
        services.AddSingleton<INotificationTaskSource, SeamNotificationTaskSource>();

        // BC-06 → BC-02 : store des contenus réutilisés + catalogue d'assemblage RÉEL (Contributions + réutilisés).
        services.AddSingleton<ReusedContentStore>();
        services.AddSingleton<IContributionCatalog>(sp => new HostContributionCatalog(
            sp.GetRequiredService<RequestsModule>(), sp.GetRequiredService<ReusedContentStore>()));

        services.AddSingleton<ISignOffGateway>(sp => new HostSignOffGateway(sp));
        services.AddSingleton<IFrozenVersionChecker>(sp => new HostFrozenVersionChecker(sp));
        services.AddSingleton<ISignOffNotificationPort>(sp => new HostSignOffNotificationPort(sp));
        services.AddSingleton<IRequestsNotificationPort>(sp => new HostRequestsNotificationPort(sp));
        services.AddSingleton<IMissionTransmissionGuard>(sp => new HostMissionTransmissionGuard(sp));

        // Cloisonnement Knowledge : seam permissif (>C0/C1 refusé) par défaut, ou ACL réelle pour la garde C3.
        if (realKnowledgeCloisonnement)
            services.AddSingleton<IKnowledgeAccessPolicy>(sp => new HostKnowledgeAccessPolicy(sp.GetRequiredService<IConfidentialityPolicyStore>()));
        else
            services.AddSingleton<IKnowledgeAccessPolicy, SeamKnowledgeAccessPolicy>();

        services.AddSingleton<IMissionArchivalContextProvider, SeamMissionArchivalContextProvider>();
        services.AddSingleton<ICalendarLinkRedirector, SeamCalendarLinkRedirector>();

        // BC-06 → BC-02 : port de réemploi RÉEL (insertion + provenance), allow-list éditable + catalogue paresseux.
        services.AddSingleton<IReuseTargetGateway>(sp => new HostReuseTargetGateway(
            new[] { editableMission },
            sp.GetRequiredService<ReusedContentStore>(),
            () => sp.GetService<KnowledgeModule>()?.Catalog,
            () => DateTimeOffset.UtcNow));

        services.AddAccessModule(registerSimulatedLogin: true);
        services.AddPlanningModule();
        services.AddMissionModule();
        services.AddRequestsModule();
        services.AddDocumentsModule();
        services.AddSignOffModule();
        services.AddKnowledgeModule();
        services.AddSearchModuleInMemory();
        services.AddNotificationsModuleInMemory();

        var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        provider.EnsureAuditSchemaCreated();
        return provider;
    }

    private sealed class FixedNonProductionEnvironment : ISystemEnvironment
    {
        public EnvironmentKind Resolve() => EnvironmentKind.NonProduction;
    }
}
