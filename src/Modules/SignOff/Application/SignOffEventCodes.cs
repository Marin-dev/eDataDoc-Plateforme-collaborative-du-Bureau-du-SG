namespace EDataDoc.Modules.SignOff.Application;

/// <summary>
/// Codes canoniques EN des événements de Sign-off (vocabulaire BC-05), utilisés comme
/// <c>EventCode</c> d'audit (BC-10) et <c>TypeCode</c> de notification (BC-09).
///
/// Alignement domain-model.md (catalogue d'événements, ligne BC-05) :
/// <c>ApprovalRequested / ApprovalGranted / ChangesRequested / ApprovalRejected</c>.
///
/// NOTE d'intégration (BC-10) : le catalogue d'audit livré au titre d'US-004 couvre
/// <c>ApprovalGranted / ChangesRequested / ApprovalRejected</c> mais **pas encore**
/// <c>ApprovalRequested</c>. L'ajout de ce type au catalogue BC-10 est un point d'intégration
/// signalé (voir note d'implémentation US-050 / US-053) ; BC-05 émet le code via son port sans
/// modifier le contrat transverse.
/// </summary>
public static class SignOffEventCodes
{
    public const string ApprovalRequested = "ApprovalRequested";
    public const string ApprovalGranted = "ApprovalGranted";
    public const string ChangesRequested = "ChangesRequested";
    public const string ApprovalRejected = "ApprovalRejected";
}
