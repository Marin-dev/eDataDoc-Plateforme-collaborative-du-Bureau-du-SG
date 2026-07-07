namespace EDataDoc.Modules.SignOff.Domain;

/// <summary>
/// Configuration de la **profondeur** du workflow de Sign-off pour une portée donnée
/// (type de document / type de mission) — US-092, R-SGN-04 / DEC-0016.
///
/// Invariant fort : la profondeur est un entier <b>&gt;= 1</b>. Une configuration à 0 étape est
/// **interdite** (au moins une approbation avant toute transmission) — protégé côté domaine, pas
/// seulement UI. Le <b>défaut</b> est mono-étape ; un preset <c>DSG → SGM</c> à deux étapes est
/// fourni. Les règles de routage dynamiques complexes sont hors périmètre MVP.
///
/// Value Object immuable : toute reconfiguration produit une nouvelle instance (traçable avant/après).
/// </summary>
public sealed record SignOffDepthConfiguration
{
    /// <summary>Nombre maximal d'étapes admis au MVP (garde-fou de simplicité — « workflow le plus simple possible »).</summary>
    public const int MaxDepth = 5;

    /// <summary>Clé de portée (ex. « Speech », « BriefingNote », « Mission:HighLevel »). Non vide.</summary>
    public string ScopeKey { get; }

    /// <summary>Étapes ordonnées 1..n (au moins une).</summary>
    public IReadOnlyList<SignOffStep> Steps { get; }

    /// <summary>Profondeur (n) = nombre d'étapes.</summary>
    public int Depth => Steps.Count;

    private SignOffDepthConfiguration(string scopeKey, IReadOnlyList<SignOffStep> steps)
    {
        ScopeKey = scopeKey;
        Steps = steps;
    }

    /// <summary>
    /// Construit une configuration à partir d'une liste ordonnée de rôles approbateurs. Rejette
    /// une profondeur nulle ou &gt; <see cref="MaxDepth"/> (validation serveur, US-092).
    /// </summary>
    public static SignOffDepthConfiguration FromApproverRoles(string scopeKey, IReadOnlyList<string> approverRolesInOrder)
    {
        if (string.IsNullOrWhiteSpace(scopeKey))
            throw new SignOffValidationException("La portée de configuration du Sign-off est obligatoire.");
        ArgumentNullException.ThrowIfNull(approverRolesInOrder);

        if (approverRolesInOrder.Count < 1)
            throw new SignOffValidationException("Profondeur de Sign-off invalide : au moins une étape d'approbation est requise (0 interdit).");
        if (approverRolesInOrder.Count > MaxDepth)
            throw new SignOffValidationException($"Profondeur de Sign-off invalide : maximum {MaxDepth} étapes au MVP.");

        var steps = new List<SignOffStep>(approverRolesInOrder.Count);
        for (var i = 0; i < approverRolesInOrder.Count; i++)
            steps.Add(SignOffStep.Create(i + 1, approverRolesInOrder[i]));

        return new SignOffDepthConfiguration(scopeKey.Trim(), steps);
    }

    /// <summary>Défaut mono-étape : une seule approbation SGM (P02) avant transmission.</summary>
    public static SignOffDepthConfiguration DefaultSingleStep(string scopeKey) =>
        FromApproverRoles(scopeKey, new[] { "P02" });

    /// <summary>Preset à deux étapes DSG (P03) puis SGM (P02).</summary>
    public static SignOffDepthConfiguration PresetDsgThenSgm(string scopeKey) =>
        FromApproverRoles(scopeKey, new[] { "P03", "P02" });

    /// <summary>Instancie les étapes pour un nouveau Sign-off (copie défensive des VO immuables).</summary>
    public IReadOnlyList<SignOffStep> BuildSteps() => Steps.ToList();
}
