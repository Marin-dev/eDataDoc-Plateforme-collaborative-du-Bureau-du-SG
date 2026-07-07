using Edatadoc.Access.Domain;
using EDataDoc.Modules.Documents.Domain;

namespace EDataDoc.Modules.Documents.Application;

/// <summary>
/// Fonctions pures partagées par la consolidation (US-040) et l'assemblage (US-041) : revalidation
/// R-CON-03 contre le catalogue BC-03 et calcul de la classification/Department résultantes (héritage du
/// niveau le plus élevé — R-FIN-01 / SEC-REQ). Aucun effet de bord : ni audit, ni persistance.
/// </summary>
public static class AssemblySupport
{
    /// <summary>Résultat de revalidation d'une sélection de Contributions contre R-CON-03.</summary>
    public sealed record SelectionCheck(
        bool Ok,
        IReadOnlyList<ContributionDescriptor> Descriptors,
        string? Reason);

    /// <summary>
    /// Revalide que chaque Contribution référencée existe, est <c>Submitted</c> ET <c>SelectableForAssembly</c>
    /// (R-CON-03, R-FIN-02). Toute Contribution manquante ou non conforme fait échouer la sélection : on ne
    /// consomme JAMAIS une contribution non soumise (abuse US-040/US-041).
    /// </summary>
    public static SelectionCheck Revalidate(IContributionCatalog catalog, IReadOnlyList<ContributionRef> refs)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        if (refs is null || refs.Count == 0)
            return new SelectionCheck(false, Array.Empty<ContributionDescriptor>(), "Aucune contribution sélectionnée.");

        var descriptors = new List<ContributionDescriptor>();
        foreach (var reference in refs)
        {
            if (!catalog.TryGet(reference, out var descriptor))
                return new SelectionCheck(false, descriptors, $"Contribution introuvable: {reference.Value}");
            if (!descriptor.Submitted || !descriptor.SelectableForAssembly)
                return new SelectionCheck(false, descriptors,
                    $"Contribution non conforme R-CON-03 (non soumise ou non sélectionnable): {reference.Value}");
            descriptors.Add(descriptor);
        }
        return new SelectionCheck(true, descriptors, null);
    }

    /// <summary>Classification résultante = la plus élevée des Contributions (héritage C2/C3).</summary>
    public static ConfidentialityLevel HighestClassification(IEnumerable<ContributionDescriptor> descriptors)
    {
        var max = ConfidentialityLevel.PublicInternal;
        foreach (var d in descriptors)
            if (d.Classification > max) max = d.Classification;
        return max;
    }

    /// <summary>
    /// Department retenue pour l'habilitation C3 : celle d'une Contribution <c>HighlyConfidential</c> (la
    /// première rencontrée), sinon null. Sert la garde de lecture C3 (SEC-REQ-07).
    /// </summary>
    public static Department? OwnerDepartmentForC3(IEnumerable<ContributionDescriptor> descriptors)
    {
        foreach (var d in descriptors)
            if (d.Classification == ConfidentialityLevel.HighlyConfidential && !string.IsNullOrWhiteSpace(d.DepartmentCode))
                return Department.Of(d.DepartmentCode);
        return null;
    }
}
