using EDataDoc.Modules.SignOff.Application;
using EDataDoc.Modules.SignOff.Domain;

namespace EDataDoc.Modules.SignOff.Tests.Tests;

/// <summary>US-053 — Tracer de façon immuable les décisions d'approbation (intégration BC-10).</summary>
public static class Us053AuditTraceTests
{
    public static async Task Run(TestRunner t)
    {
        t.Section("US-053 — Trace immuable des décisions d'approbation");

        // Scenario: Nominal - trace d'une approbation (approbateur / horodatage serveur / version).
        {
            var ctx = new TestContext();
            var v = await ctx.Module.RequestApproval.RequestAsync(new RequestApprovalCommand
            {
                Actor = TestContext.P03, Target = TestContext.FinalDoc("FD-1", "v1", "M1"),
                Confidentiality = SignOffConfidentiality.Confidential,
            });
            await ctx.Module.RecordDecision.DecideAsync(new RecordDecisionCommand
            {
                Actor = TestContext.P02, SignOffId = v.SignOffId, Verdict = ApprovalVerdict.Approve,
            });

            var entry = ctx.Audit.Last(SignOffEventCodes.ApprovalGranted);
            t.Check("Entrée d'audit créée", entry is not null);
            t.Check("Approbateur = P02", entry?.ActorRole == "P02" && entry.ActorId == "prof-002");
            t.Check("Version exacte = v1 (R-SGN-02)", entry?.Target.Version == "v1");
            t.Check("Horodatage serveur", entry?.OccurredAt == ctx.Clock.UtcNow);
        }

        // Scenario: Abuse AB-09 - l'horodatage serveur prime ; aucune valeur client ne peut être injectée.
        {
            var ctx = new TestContext();
            var v = await ctx.Module.RequestApproval.RequestAsync(new RequestApprovalCommand
            {
                Actor = TestContext.P03, Target = TestContext.FinalDoc("FD-2", "v1", "M1"),
                Confidentiality = SignOffConfidentiality.Confidential,
            });

            // On avance l'horloge serveur juste avant la décision : la trace doit refléter l'heure SERVEUR
            // du moment de la décision, jamais une heure fournie côté client (il n'existe aucun champ pour cela).
            ctx.Clock.Advance(TimeSpan.FromHours(3));
            var expected = ctx.Clock.UtcNow;
            await ctx.Module.RecordDecision.DecideAsync(new RecordDecisionCommand
            {
                Actor = TestContext.P02, SignOffId = v.SignOffId, Verdict = ApprovalVerdict.Approve,
            });

            var entry = ctx.Audit.Last(SignOffEventCodes.ApprovalGranted);
            t.Check("AB-09 : horodatage = heure serveur de la décision", entry?.OccurredAt == expected);
            t.Check("AB-09 : jamais une heure forgée passée (1999…)", entry!.OccurredAt.Year == 2026);
        }

        // Scenario: Append-only / exactly-once - un rejeu du même événement ne crée pas de doublon (R-AUD-01).
        {
            var ctx = new TestContext();
            var v = await ctx.Module.RequestApproval.RequestAsync(new RequestApprovalCommand
            {
                Actor = TestContext.P03, Target = TestContext.FinalDoc("FD-3", "v1", "M1"),
                Confidentiality = SignOffConfidentiality.Confidential,
            });
            await ctx.Module.RecordDecision.DecideAsync(new RecordDecisionCommand
            {
                Actor = TestContext.P02, SignOffId = v.SignOffId, Verdict = ApprovalVerdict.Approve,
            });
            // Rejouer la même décision (idempotence via la clé déterministe du dispatcher).
            var signOff = await ctx.Module.Repository.GetAsync(v.SignOffId);
            await new SignOffEventDispatcherProbe(ctx).ReplayGrantedAsync(signOff!);

            t.Check("Rejeu → pas de doublon (une seule entrée ApprovalGranted)",
                ctx.Audit.Count(SignOffEventCodes.ApprovalGranted) == 1);
        }

        // Scenario: AB-11 - immuabilité structurelle : le port d'audit n'expose aucune mutation/suppression.
        {
            // Vérification de conception : ISignOffAuditSink ne déclare que RecordAsync (append).
            var methods = typeof(EDataDoc.Modules.SignOff.Application.Ports.ISignOffAuditSink).GetMethods();
            var onlyAppend = methods.Length == 1 && methods[0].Name == "RecordAsync";
            t.Check("AB-11 : port audit append-only (aucune API update/delete)", onlyAppend);
        }

        // Scenario: Etat Vide - aucune décision encore prise (l'AuditTrail lecture seule affiche « aucune décision »).
        {
            var ctx = new TestContext();
            await ctx.Module.RequestApproval.RequestAsync(new RequestApprovalCommand
            {
                Actor = TestContext.P03, Target = TestContext.FinalDoc("FD-4", "v1", "M2"),
                Confidentiality = SignOffConfidentiality.Confidential,
            });
            t.Check("Aucune décision tracée (ni granted/changes/rejected)",
                !ctx.Audit.Has(SignOffEventCodes.ApprovalGranted)
                && !ctx.Audit.Has(SignOffEventCodes.ChangesRequested)
                && !ctx.Audit.Has(SignOffEventCodes.ApprovalRejected));
        }
    }
}

/// <summary>
/// Sonde de test qui rejoue l'écriture d'audit d'une approbation via le même mécanisme de clé
/// d'idempotence, pour prouver l'exactly-once côté trace (sans réémettre depuis l'aggregate).
/// </summary>
internal sealed class SignOffEventDispatcherProbe
{
    private readonly TestContext _ctx;
    public SignOffEventDispatcherProbe(TestContext ctx) => _ctx = ctx;

    public Task ReplayGrantedAsync(SignOffProcess signOff)
    {
        var decision = signOff.Decisions[^1];
        return _ctx.Audit.RecordAsync(new EDataDoc.Modules.SignOff.Application.Ports.SignOffAuditRecord
        {
            IdempotencyKey = $"signoff-{signOff.SignOffId}-step{decision.StepIndex}-{SignOffEventCodes.ApprovalGranted}-{decision.TargetVersion}",
            EventCode = SignOffEventCodes.ApprovalGranted,
            ActorId = decision.ApproverId,
            ActorRole = decision.ApproverRole,
            Target = signOff.Target,
            OccurredAt = decision.DecidedAt,
        });
    }
}
