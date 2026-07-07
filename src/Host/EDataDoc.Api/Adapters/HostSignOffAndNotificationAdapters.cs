using Edatadoc.Access.Domain;
using EDataDoc.Modules.Documents;
using EDataDoc.Modules.Documents.Application;
using EDataDoc.Modules.Documents.Domain;
using EDataDoc.Modules.Mission;
using EDataDoc.Modules.Mission.Application;
using EDataDoc.Modules.Mission.Domain;
using EDataDoc.Modules.Notifications.Application;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.SignOff;
using EDataDoc.Modules.SignOff.Application;
using EDataDoc.Modules.SignOff.Application.Ports;
using EDataDoc.Modules.SignOff.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace EDataDoc.Api.Adapters;

// ================================================================================================
//  CORRECTIF D'ALIGNEMENT T-006-F1 / F2 — Prises inter-BC RÉELLES de FLUX DE DONNÉES :
//    · BC-04 (Documents) -> BC-05 (Sign-off)  : création d'un Sign-off réel à la soumission (US-044/050).
//    · BC-05 (Sign-off)  -> BC-09 (Notifications) : émission réelle des notifications de décision.
//    · BC-03 (Requests)  -> BC-09 (Notifications) : émission réelle « demande reçue / contribution soumise ».
//
//  INVARIANT (ADR-001/012 §2) : ces adaptateurs COMPOSENT des services DÉJÀ testés ; ils n'ajoutent AUCUNE
//  logique métier (aucune règle d'autorisation, aucun workflow réécrit). Ils résolvent le module propriétaire
//  PARESSEUSEMENT (IServiceProvider) pour rompre le cycle DI BC-04 <-> BC-05 sans capturer de service scoped.
//  Références par IDENTITÉ seule (aucune FK inter-modules). Bornés NonProduction par le composition root.
// ================================================================================================

/// <summary>
/// BC-04 -> BC-05 : prise RÉELLE de sign-off (remplace <c>SeamSignOffGateway</c>). À la soumission d'une
/// version figée (US-044), crée un Sign-off réel dans BC-05 (US-050) VIA le service testé
/// <see cref="RequestApprovalService"/> — au nom de l'acteur serveur porté par la soumission. Idempotent :
/// re-soumettre la même version (même identité <c>signoff:FinalDocument:{id}@{ver}</c>) est un no-op.
/// </summary>
public sealed class HostSignOffGateway : ISignOffGateway
{
    private readonly IServiceProvider _services;

    public HostSignOffGateway(IServiceProvider services) =>
        _services = services ?? throw new ArgumentNullException(nameof(services));

    public void SubmitForSignOff(SignOffSubmission submission)
    {
        ArgumentNullException.ThrowIfNull(submission);

        var module = _services.GetRequiredService<SignOffModule>();

        var target = SignOffTarget.Create(
            SignOffTargetKind.FinalDocument,
            submission.FinalDocId.Value,
            submission.VersionId.Value,
            submission.Mission.Value);

        var command = new RequestApprovalCommand
        {
            Actor = ActorContext.FromTrustedSession(
                submission.ActorProfileId, SignOffActorMapping.RoleCodeOfName(submission.ActorRoleName)),
            Target = target,
            Confidentiality = MapConfidentiality(submission.Classification),
        };

        try
        {
            // Service testé BC-05 : garde d'accès + version figeable (HostFrozenVersionChecker) + création
            // Requested/InReview + trace/notification. Bloquant volontaire (store in-memory, aucun contexte
            // de synchronisation ASP.NET Core -> pas de deadlock).
            module.RequestApproval.RequestAsync(command).GetAwaiter().GetResult();
        }
        catch (SignOffValidationException)
        {
            // Déjà créé pour cette cible versionnée (re-soumission) ou cible non figeable transitoire :
            // idempotent — BC-04 a déjà figé la version, aucune régression du parcours documentaire.
        }
        catch (SignOffAuthorizationException)
        {
            // BC-04 a déjà autorisé la soumission (P03 + mission) ; un refus BC-05 ne casse pas le figement.
        }
    }

    public void InvalidateInProgress(FinalDocId finalDocId, DocumentVersionId versionId)
    {
        // R-SGN-03 : une nouvelle version supersède la précédente. La règle « nouvelle version = nouveau
        // Sign-off » (US-054) est STRUCTURELLE côté BC-05 (identité liée à la version exacte) : le Sign-off
        // de l'ancienne version devient simplement caduc (aucun report). Aucune écriture rétroactive requise.
    }

    private static SignOffConfidentiality MapConfidentiality(ConfidentialityLevel level) => level switch
    {
        ConfidentialityLevel.HighlyConfidential => SignOffConfidentiality.HighlyConfidential,
        ConfidentialityLevel.Confidential => SignOffConfidentiality.Confidential,
        _ => SignOffConfidentiality.PublicInternal,
    };
}

/// <summary>
/// BC-04 -> BC-05 : vérificateur RÉEL de version figée (remplace <c>SeamFrozenVersionChecker</c>). Confirme,
/// avant création d'un Sign-off (US-050), que la cible référence une version EXISTANTE et FIGÉE (R-FIN-04)
/// dans le référentiel BC-04 testé. Résolution paresseuse de <see cref="DocumentsModule"/> (rupture du cycle DI).
/// </summary>
public sealed class HostFrozenVersionChecker : IFrozenVersionChecker
{
    private readonly IServiceProvider _services;

    public HostFrozenVersionChecker(IServiceProvider services) =>
        _services = services ?? throw new ArgumentNullException(nameof(services));

    public bool IsFreezableExistingVersion(SignOffTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);

        var store = _services.GetRequiredService<DocumentsModule>().Documents;

        FinalDocId docId;
        try { docId = FinalDocId.Of(target.TargetId); }
        catch (DocumentsValidationException) { return false; }

        if (!store.TryGet(docId, out var document))
            return false;

        var version = document.Versions.FirstOrDefault(v => string.Equals(v.Id.Value, target.Version, StringComparison.Ordinal));
        // Existante ET figée : BC-04 fige la version courante AVANT d'appeler la prise (R-FIN-04).
        return version is not null && version.IsFrozen;
    }
}

/// <summary>
/// BC-05 -> BC-09 : émission RÉELLE des notifications de décision (remplace <c>SeamSignOffNotificationPort</c>).
/// Mappe une <see cref="SignOffNotification"/> sur le service testé <see cref="NotificationEmitter"/> (BC-09).
/// Résout l'émetteur (scoped) dans un scope éphémère : aucun couplage singleton -> scoped capturé.
/// </summary>
public sealed class HostSignOffNotificationPort : ISignOffNotificationPort
{
    private readonly IServiceProvider _services;

    public HostSignOffNotificationPort(IServiceProvider services) =>
        _services = services ?? throw new ArgumentNullException(nameof(services));

    public async Task NotifyAsync(SignOffNotification notification, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notification);

        using var scope = _services.CreateScope();
        var emitter = scope.ServiceProvider.GetRequiredService<NotificationEmitter>();

        await emitter.EmitAsync(new EmitNotificationCommand(
            IdempotencyKey: notification.IdempotencyKey,
            TypeCode: notification.TypeCode,
            MissionId: notification.Target.MissionId,
            MissionLabel: null,
            BoundedContext: "BC-05",
            OwnerDepartment: null,
            Confidentiality: MapConfidentiality(notification.Confidentiality),
            RecipientProfileId: notification.RecipientProfileId), cancellationToken);
    }

    private static ConfidentialityLevel MapConfidentiality(SignOffConfidentiality level) => level switch
    {
        SignOffConfidentiality.HighlyConfidential => ConfidentialityLevel.HighlyConfidential,
        SignOffConfidentiality.Confidential => ConfidentialityLevel.Confidential,
        _ => ConfidentialityLevel.PublicInternal,
    };
}

/// <summary>
/// BC-03 -> BC-09 : émission RÉELLE des notifications de demande/contribution (remplace le no-op module).
/// Mappe une <see cref="RequestNotification"/> sur le service testé <see cref="NotificationEmitter"/> (BC-09).
/// </summary>
public sealed class HostRequestsNotificationPort : IRequestsNotificationPort
{
    private readonly IServiceProvider _services;

    public HostRequestsNotificationPort(IServiceProvider services) =>
        _services = services ?? throw new ArgumentNullException(nameof(services));

    public void Emit(RequestNotification notification)
    {
        ArgumentNullException.ThrowIfNull(notification);

        using var scope = _services.CreateScope();
        var emitter = scope.ServiceProvider.GetRequiredService<NotificationEmitter>();

        emitter.EmitAsync(new EmitNotificationCommand(
            IdempotencyKey: notification.IdempotencyKey,
            TypeCode: notification.TypeCode,
            MissionId: notification.MissionId,
            MissionLabel: notification.MissionLabel,
            BoundedContext: "BC-03",
            OwnerDepartment: notification.OwnerDepartment,
            Confidentiality: notification.Confidentiality,
            RecipientProfileId: notification.RecipientProfileId)).GetAwaiter().GetResult();
    }
}

/// <summary>
/// BC-03 → BC-02 : prise RÉELLE de rattachement d'une demande d'inputs au <c>MissionWorkspace</c> (remplace le
/// no-op module <c>NoOpMissionRequestLinkPort</c>). À la création d'une <c>InputRequest</c> rattachée à une
/// mission (US-030), référence la demande dans le
/// workspace BC-02 (compteur « Demandes d'inputs » de l'espace mission, US-021) VIA le service testé
/// <c>MissionWorkspaceService.LinkInputRequest</c>. Référence par IDENTITÉ seule (aucune FK, aucun agrégat
/// traversé — schemas-integration.md §BC-02↔BC-03). Résolution PARESSEUSE de <see cref="MissionModule"/>
/// (rupture d'un éventuel cycle DI BC-02 ↔ BC-03, comme <see cref="HostSignOffGateway"/>). No-op gracieux
/// (côté service BC-02) si la mission n'est pas provisionnée.
/// </summary>
public sealed class HostMissionRequestLinkPort : IMissionRequestLinkPort
{
    private readonly IServiceProvider _services;

    public HostMissionRequestLinkPort(IServiceProvider services) =>
        _services = services ?? throw new ArgumentNullException(nameof(services));

    public void LinkInputRequest(string missionId, string requestId)
    {
        var module = _services.GetRequiredService<MissionModule>();
        // Service testé BC-02 : charge le workspace, ajoute la référence (idempotent) et sauvegarde. Le résultat
        // (Ok/no-op/Unavailable) n'est pas propagé : le rattachement est un effet de projection best-effort — la
        // demande a déjà été persistée par BC-03 (source de vérité), aucune référence orpheline possible.
        module.Workspace.LinkInputRequest(missionId, requestId);
    }
}

/// <summary>
/// BC-02 → BC-04 + BC-05 : garde de transmission RÉELLE (US-052 / R-SGN-01 / SEC-REQ-16), appelée par
/// <c>MissionWorkspaceService.Transition</c> AVANT <c>SignedOff → Delivered</c> (remplace le défaut
/// FAIL-CLOSED du module). Compose deux lanes propriétaires SANS réécrire leur logique (INVARIANT ADR-001) :
/// <list type="bullet">
///   <item>BC-04 (Documents) fournit la ou les versions FAISANT FOI de la mission (référentiel de la version exacte) ;</item>
///   <item>BC-05 (Sign-off) vérifie qu'un Sign-off APPROUVÉ existe pour CETTE version exacte
///     (<c>SignOffTransmissionGuard.CheckAsync</c> — piège v1 approuvée / v2 courante).</item>
/// </list>
/// Résolution PARESSEUSE des modules (IServiceProvider) pour rompre tout cycle DI (comme
/// <see cref="HostSignOffGateway"/>). Références par IDENTITÉ seule (aucune FK inter-modules). FAIL-CLOSED :
/// si BC-04 ne renvoie AUCUNE version faisant foi (rien de signé à livrer) ou refuse la lecture, la
/// transmission est BLOQUÉE. Verdicts et motifs neutres (aucune divulgation).
/// </summary>
public sealed class HostMissionTransmissionGuard : IMissionTransmissionGuard
{
    private readonly IServiceProvider _services;

    public HostMissionTransmissionGuard(IServiceProvider services) =>
        _services = services ?? throw new ArgumentNullException(nameof(services));

    public MissionTransmissionVerdict CheckBeforeDelivery(AccessProfile actor, MissionId missionId)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(missionId);

        var documents = _services.GetRequiredService<DocumentsModule>();
        var signOff = _services.GetRequiredService<SignOffModule>();

        // Versions FAISANT FOI de la mission (référentiel BC-04). Lecture cloisonnée serveur : un refus/erreur
        // → fail-closed (on ne transmet pas ce qu'on ne peut pas vérifier).
        var currentResult = documents.Consultation.ListCurrentForMission(actor, missionId.Value);
        if (!currentResult.Success)
            return MissionTransmissionVerdict.Block(MissionTransmissionVerdict.NotVerifiable);

        var currentVersions = currentResult.Value!;
        if (currentVersions.Count == 0)
            // Aucune version faisant foi → rien de signé à livrer au SG (R-MIS-02).
            return MissionTransmissionVerdict.Block(MissionTransmissionVerdict.NoApprovedSignOff);

        // Acteur serveur (P03 orchestrateur) mappé sur le contrat BC-05. La garde vérifie CanTransmit + Sign-off
        // approuvé sur la VERSION EXACTE de chaque document faisant foi. Un seul document non approuvé bloque tout.
        var signOffActor = SignOffActorMapping.ToActor(actor);
        foreach (var version in currentVersions)
        {
            var target = SignOffTarget.Create(
                SignOffTargetKind.FinalDocument, version.FinalDocId, version.VersionId, version.MissionId);

            // Store in-memory, aucun contexte de synchronisation ASP.NET Core → pas de deadlock (cf. HostSignOffGateway).
            var check = signOff.TransmissionGuard.CheckAsync(signOffActor, target).GetAwaiter().GetResult();
            if (!check.Allowed)
                return MissionTransmissionVerdict.Block(check.ReasonCode ?? MissionTransmissionVerdict.VersionNotApproved);
        }

        return MissionTransmissionVerdict.Allow();
    }
}

/// <summary>
/// Traduit un rôle BC-08 en code canonique « P0x » attendu par la politique d'autorisation BC-05
/// (<c>RoleBasedSignOffAuthorization</c>) : préfixe du nom d'enum (« P03_DSG » -> « P03 »). Source unique
/// pour le host (aligné sur AdministrationApiEndpoints.RoleCodeOf).
/// </summary>
internal static class SignOffActorMapping
{
    public static string RoleCodeOf(Role role) => RoleCodeOfName(role.ToString());

    public static string RoleCodeOfName(string roleName)
    {
        if (string.IsNullOrWhiteSpace(roleName)) return roleName;
        var separator = roleName.IndexOf('_');
        return separator > 0 ? roleName[..separator] : roleName;
    }

    public static ActorContext ToActor(Edatadoc.Access.Domain.AccessProfile profile) =>
        ActorContext.FromTrustedSession(profile.ProfileId, RoleCodeOf(profile.Role), profile.Role.ToString());
}
