namespace Edatadoc.Access.Domain;

/// <summary>
/// Décrit une ressource ciblée à une frontière de Bounded Context, telle que vue par la garde d'accès.
/// La garde n'a pas besoin du contenu : seulement l'identité, le BC, la Department propriétaire
/// (cloisonnement R-ACC-03) et la classification (C3 → SEC-REQ-07).
/// </summary>
/// <param name="ResourceId">Identifiant soumis (validé et confronté au périmètre — R-INP-06 anti-IDOR).</param>
/// <param name="BoundedContext">BC propriétaire (ex. "BC-03").</param>
/// <param name="OwnerDepartment">Department propriétaire, ou null si la ressource n'est pas cloisonnée par Department.</param>
/// <param name="Confidentiality">Niveau de confidentialité de la ressource.</param>
public sealed record ResourceDescriptor(
    string ResourceId,
    string BoundedContext,
    Department? OwnerDepartment,
    ConfidentialityLevel Confidentiality);
