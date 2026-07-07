using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Planning.Application;
using EDataDoc.Modules.Planning.Infrastructure;

namespace EDataDoc.Modules.Planning;

/// <summary>
/// Composition root du Bounded Context BC-01 (Planning &amp; Calendar).
/// Expose les services applicatifs de la lane :
/// <see cref="Registration"/> (US-011), <see cref="Decisions"/> (US-012),
/// <see cref="Calendar"/> (US-010), <see cref="Search"/> (US-013), <see cref="Meetings"/> (US-023).
///
/// Réutilise le contrat transverse BC-08 (types <c>AccessProfile</c>, <c>Role</c>,
/// <c>ConfidentialityLevel</c>, port <c>IClock</c>) SANS le modifier. La frontière d'audit (BC-10)
/// est branchée par le PORT <see cref="IPlanningAuditSink"/> — l'adaptateur append-only réel est
/// fourni par la lane BC-10 à l'intégration ; ici un double de test l'implémente.
/// </summary>
public sealed class PlanningModule
{
    public IEngagementStore Engagements { get; }
    public CalendarVisibilityPolicy Visibility { get; }
    public RegisterEngagementService Registration { get; }
    public EngagementDecisionService Decisions { get; }
    public CalendarQueryService Calendar { get; }
    public EngagementSearchService Search { get; }
    public MeetingService Meetings { get; }

    public PlanningModule(
        IPlanningAuditSink audit,
        IClock? clock = null,
        IEngagementStore? store = null,
        IEngagementIdFactory? idFactory = null,
        CalendarVisibilityPolicy? visibility = null,
        IReadOnlySet<Role>? restrictedCalendarGroup = null)
    {
        ArgumentNullException.ThrowIfNull(audit);

        var theClock = clock ?? new SystemClock();
        Engagements = store ?? new InMemoryEngagementStore();
        var engagementIds = idFactory ?? new SequentialEngagementIdFactory("ENG");
        var meetingIds = idFactory ?? new SequentialEngagementIdFactory("MTG");
        Visibility = visibility ?? new CalendarVisibilityPolicy(restrictedCalendarGroup);

        Registration = new RegisterEngagementService(Engagements, engagementIds, audit, theClock);
        Decisions = new EngagementDecisionService(Engagements, audit, theClock);
        Calendar = new CalendarQueryService(Engagements, Visibility, audit, theClock);
        Search = new EngagementSearchService(Engagements, Visibility, audit, theClock);
        Meetings = new MeetingService(Engagements, audit, theClock, meetingIds);
    }
}
