using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Knowledge.Domain;
using EDataDoc.Modules.Knowledge.Infrastructure;

namespace EDataDoc.Modules.Knowledge.Application;

/// <summary>
/// Service applicatif O4 : DataDoc Wall — mur d'annonces / d'actualités du Bureau du SG (spec
/// 02-ui/ecrans/knowledge-centre-datadoc-wall.md).
///
/// Gardes (toutes CÔTÉ SERVEUR) :
///   - <b>Lecture</b> : le fil ne matérialise QUE les annonces habilitées pour l'Access Profile courant
///     (cloisonnement R-ACC-04 / R-SRC-02 via <see cref="IKnowledgeAccessPolicy"/>, refus par défaut). Une
///     annonce hors périmètre N'EXISTE PAS dans la réponse (aucune fuite d'existence).
///   - <b>Écriture</b> : la publication est réservée P03/P07 (<see cref="KnowledgeCommandPolicy.CanPublishWallPost"/>) ;
///     sinon 403 NEUTRE journalisé (abuse case). Titre/corps NEUTRALISÉS/bornés au domaine (anti-XSS au sink) ;
///     horodatage SERVEUR (SEC-REQ-17) ; publication tracée (BC-10).
/// </summary>
public sealed class DataDocWallService
{
    private readonly IDataDocWallStore _store;
    private readonly IKnowledgeAccessPolicy _access;
    private readonly IKnowledgeIdFactory _ids;
    private readonly IKnowledgeAuditSink _audit;
    private readonly IClock _clock;

    public DataDocWallService(
        IDataDocWallStore store, IKnowledgeAccessPolicy access, IKnowledgeIdFactory ids,
        IKnowledgeAuditSink audit, IClock clock)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _access = access ?? throw new ArgumentNullException(nameof(access));
        _ids = ids ?? throw new ArgumentNullException(nameof(ids));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>Fil du DataDoc Wall (O4) : annonces habilitées, ordre ANTÉ-CHRONOLOGIQUE. État Vide = sortie côté UI.</summary>
    public KnowledgeResult<WallView> ListPosts(AccessProfile actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        IReadOnlyList<DataDocWallPost> all;
        try { all = _store.All(); }
        catch (KnowledgeStoreUnavailableException) { return KnowledgeResult<WallView>.Unavailable(); }

        var posts = all
            .Where(p => _access.CanAccess(actor, p.Department, p.Confidentiality))
            .OrderByDescending(p => p.PublishedAt)
            .ThenByDescending(p => p.Id.Value, StringComparer.Ordinal)
            .Select(ToView)
            .ToList();

        return KnowledgeResult<WallView>.Ok(new WallView(posts));
    }

    /// <summary>Publie une annonce (O4). Garde de rôle P03/P07 (403 neutre + journalisé sinon), horodatage serveur, trace BC-10.</summary>
    public KnowledgeResult<WallPostView> Publish(AccessProfile actor, PublishWallPostCommand command)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        // 1. Autorisation rôle (garde serveur) — refus NEUTRE journalisé (abuse case).
        if (!KnowledgeCommandPolicy.CanPublishWallPost(actor.Role))
        {
            Deny(actor, null, "WallPostPublishAttempt", "SecurityEvent:UnauthorizedWallPublish");
            return KnowledgeResult<WallPostView>.Forbidden();
        }

        // 2. Construction du read model (sanitize/borne au domaine) — validation → 422 avec champ.
        DataDocWallPost post;
        try
        {
            var department = string.IsNullOrWhiteSpace(command.DepartmentCode) ? null : Department.Of(command.DepartmentCode);
            post = DataDocWallPost.Publish(
                WallPostId.Of(_ids.NewWallPostId()), command.Title, command.Body, command.Category,
                actor.ProfileId, _clock.UtcNow, command.Confidentiality, department, command.RelatedMissionId);
        }
        catch (KnowledgeValidationException ex) { return KnowledgeResult<WallPostView>.Invalid(ex.Field, ex.Message); }
        catch (ArgumentException ex) { return KnowledgeResult<WallPostView>.Invalid("department", ex.Message); }

        // 3. Persistance.
        try { _store.Save(post); }
        catch (KnowledgeStoreUnavailableException) { return KnowledgeResult<WallPostView>.Unavailable(); }

        _audit.Record(new KnowledgeAuditEntry(
            _clock.UtcNow, actor.ProfileId, "WallPostPublished", post.Id.Value, "Recorded",
            $"category={post.Category};confidentiality={post.Confidentiality}"));

        return KnowledgeResult<WallPostView>.Ok(ToView(post));
    }

    internal static WallPostView ToView(DataDocWallPost p) =>
        new(p.Id.Value, p.Title, p.Body, p.Category, p.PublishedBy, p.PublishedAt, p.Confidentiality,
            p.Department?.Code, p.RelatedMissionId);

    private void Deny(AccessProfile actor, string? target, string evt, string detail) =>
        _audit.Record(new KnowledgeAuditEntry(_clock.UtcNow, actor.ProfileId, evt, target, "Denied", detail));
}
