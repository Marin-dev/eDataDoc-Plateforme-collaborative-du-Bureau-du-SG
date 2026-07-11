using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Documents.Domain;

namespace EDataDoc.Modules.Documents.Application;

/// <summary>
/// Politique d'autorisation des COMMANDES BC-04 (écritures : assemblage, upload, marquage SoT, soumission).
/// Refus par défaut, décision SERVEUR (l'auth simulée US-001 ne fournit qu'un rôle revendiqué).
///
/// INTÉGRATION (BC-08) — DEC-0072 : les commandes de production documentaire (consolider, assembler,
/// uploader, marquer faisant foi, soumettre au sign-off) ont été PROMUES dans l'ensemble fermé
/// <c>AccessAction</c> (contrat possédé par BC-08). Cette politique DÉLÈGUE désormais la capacité role ×
/// action à la <see cref="AuthorizationMatrix"/> (point de vérité unique) au lieu de dupliquer les rôles
/// en dur : plus de dérive possible entre la matrice partagée et la politique locale.
///
/// Persona pivot = P03 (DSG/Advisor), orchestrateur DataDoc de la mission (US-040..044) — DEC-0075. Le suivi
/// « habilité sur la mission » est appliqué EN PLUS par le port <c>IMissionAuthorization</c> ; le cloisonnement
/// Department / la confidentialité C3 restent appliqués par la garde et les ACL de ressource BC-08.
/// </summary>
public static class DocumentsCommandPolicy
{
    // Point de vérité unique role × action (DEC-0072). Table partagée = AuthorizationMatrix.Default(),
    // identique à l'instance câblée en DI (AccessModule) et utilisée par la garde d'accès BC-08.
    private static readonly AuthorizationMatrix Matrix = AuthorizationMatrix.Default();

    /// <summary>US-040..044 : le pivot DataDoc (P03 DSG/Advisor) consolide, assemble, uploade, marque et soumet.</summary>
    public static bool IsDataDocAssembler(Role role) => role == Role.P03_DSG;

    /// <summary>US-040 : consulter les contributions retenables pour consolidation.</summary>
    public static bool CanConsolidate(Role role) => Matrix.IsPermitted(role, AccessAction.ConsolidateContributions);

    /// <summary>US-041 : déclencher l'assemblage d'un Final Document.</summary>
    public static bool CanAssemble(Role role) => Matrix.IsPermitted(role, AccessAction.AssembleFinalDocument);

    /// <summary>US-042 : uploader manuellement un Final Document.</summary>
    public static bool CanUpload(Role role) => Matrix.IsPermitted(role, AccessAction.UploadFinalDocument);

    /// <summary>US-043 : marquer/basculer la version faisant foi.</summary>
    public static bool CanMarkSourceOfTruth(Role role) => Matrix.IsPermitted(role, AccessAction.MarkSourceOfTruth);

    /// <summary>US-044 : soumettre une version au sign-off (déclenche le figement).</summary>
    public static bool CanSubmitForSignOff(Role role) => Matrix.IsPermitted(role, AccessAction.SubmitForSignOff);
}

/// <summary>
/// Politique de LECTURE d'un Final Document (US-040 liste, US-061 consultation SG). Réutilise le contrat
/// transverse BC-08 SANS le réécrire :
///  - capacité de base via <see cref="AuthorizationMatrix"/> (<c>ReadDocument</c>, refus par défaut) ;
///  - confidentialité C3 via <see cref="IConfidentialityPolicyStore"/> (ACL BC-08, source de vérité unique
///    SEC-REQ-32) — un contenu <c>HighlyConfidential</c> exige une habilitation explicite (R-ACC-04).
/// Le cloisonnement « sur la mission » est appliqué séparément par <c>IMissionAuthorization</c>.
/// </summary>
public sealed class DocumentReadPolicy
{
    private readonly AuthorizationMatrix _matrix;
    private readonly IConfidentialityPolicyStore _confidentiality;

    public DocumentReadPolicy(AuthorizationMatrix matrix, IConfidentialityPolicyStore confidentiality)
    {
        _matrix = matrix ?? throw new ArgumentNullException(nameof(matrix));
        _confidentiality = confidentiality ?? throw new ArgumentNullException(nameof(confidentiality));
    }

    /// <summary>
    /// Le profil peut-il LIRE un contenu de niveau <paramref name="classification"/> rattaché à
    /// <paramref name="ownerDepartment"/> ? Capacité <c>ReadDocument</c> requise ; le C3 exige en plus une
    /// habilitation explicite (jamais accordée par la matrice seule).
    /// </summary>
    public bool CanRead(AccessProfile profile, ConfidentialityLevel classification, Department? ownerDepartment)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (!_matrix.IsPermitted(profile.Role, AccessAction.ReadDocument))
            return false;
        if (classification == ConfidentialityLevel.HighlyConfidential)
        {
            var department = ownerDepartment ?? Department.Of("_global");
            return _confidentiality.IsEntitled(profile.Role, department, ConfidentialityLevel.HighlyConfidential);
        }
        return true;
    }
}
