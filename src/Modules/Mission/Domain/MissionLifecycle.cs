namespace EDataDoc.Modules.Mission.Domain;

/// <summary>
/// Statut du cycle de vie d'une mission (VO <c>MissionLifecycleStatus</c>, domain-model.md §BC-02).
/// Aligne les 12 étapes du parcours mission. Code EN canonique ; libellé FR porté par l'UI (d2).
/// </summary>
public enum MissionLifecycleStatus
{
    Provisioned,       // étape 2 : workspace créé
    InPreparation,     // étapes 3-7 : logistique, demandes, contributions, consolidation
    PackageAssembled,  // étape 7-8 : >= 1 Final Document
    AwaitingSignOff,   // étape 8 : soumis à approbation
    SignedOff,         // approbation accordée (BC-05)
    Delivered,         // étape 8-9 : mise à disposition SG (garde R-MIS-02)
    Executed,          // étape 9 : mission réalisée
    OutcomesCaptured,  // étape 10 : outcomes saisis
    Archived           // étapes 11-12 (garde R-MIS-03)
}

/// <summary>
/// Machine à états du cycle de vie (SOURCE DE VÉRITÉ des transitions légales — R-MIS-05).
///
/// Séquence nominale + retour <c>AwaitingSignOff -&gt; InPreparation</c> (ChangesRequested, BC-05).
/// Les gardes métier fortes sont portées par l'agrégat <see cref="MissionWorkspace"/> :
///   - R-MIS-02 : <c>-&gt; Delivered</c> impose un passage préalable par <c>SignedOff</c> (garanti par la séquence).
///   - R-MIS-03 : <c>-&gt; Archived</c> impose mission <c>Executed</c> ET Mission Report renseigné.
/// Toute transition hors de cet ensemble est refusée côté serveur (aucune transition hors séquence).
/// </summary>
public static class MissionLifecycle
{
    private static readonly IReadOnlyDictionary<MissionLifecycleStatus, MissionLifecycleStatus[]> Allowed =
        new Dictionary<MissionLifecycleStatus, MissionLifecycleStatus[]>
        {
            [MissionLifecycleStatus.Provisioned] = new[] { MissionLifecycleStatus.InPreparation },
            [MissionLifecycleStatus.InPreparation] = new[] { MissionLifecycleStatus.PackageAssembled },
            [MissionLifecycleStatus.PackageAssembled] = new[] { MissionLifecycleStatus.AwaitingSignOff },
            [MissionLifecycleStatus.AwaitingSignOff] = new[]
            {
                MissionLifecycleStatus.SignedOff,
                MissionLifecycleStatus.InPreparation, // ChangesRequested (R-SGN-03 côté BC-05)
            },
            [MissionLifecycleStatus.SignedOff] = new[] { MissionLifecycleStatus.Delivered },
            [MissionLifecycleStatus.Delivered] = new[] { MissionLifecycleStatus.Executed },
            [MissionLifecycleStatus.Executed] = new[] { MissionLifecycleStatus.OutcomesCaptured },
            [MissionLifecycleStatus.OutcomesCaptured] = new[] { MissionLifecycleStatus.Archived },
            [MissionLifecycleStatus.Archived] = Array.Empty<MissionLifecycleStatus>(),
        };

    /// <summary>La transition <paramref name="from"/> -&gt; <paramref name="to"/> est-elle légale dans la machine à états ?</summary>
    public static bool IsLegal(MissionLifecycleStatus from, MissionLifecycleStatus to)
        => Allowed.TryGetValue(from, out var next) && Array.IndexOf(next, to) >= 0;
}
