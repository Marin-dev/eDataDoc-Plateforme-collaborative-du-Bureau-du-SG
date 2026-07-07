using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Mission.Domain;

namespace EDataDoc.Modules.Mission.Application;

/// <summary>
/// Politique d'autorisation des COMMANDES BC-02 (écritures : provisionner, piloter le cycle de vie,
/// rattacher de la logistique). Refus par défaut, décision SERVEUR (l'auth simulée US-001 ne fournit
/// qu'un rôle revendiqué).
///
/// INTÉGRATION (BC-08) — DEC-0072 : ces commandes d'écriture ont été PROMUES dans l'ensemble fermé
/// <c>AccessAction</c> (contrat possédé par BC-08). Cette politique DÉLÈGUE désormais la capacité
/// role × action à la <see cref="AuthorizationMatrix"/> (point de vérité unique) au lieu de dupliquer
/// les rôles en dur : plus de dérive entre la matrice partagée et la politique locale. L'habilitation
/// « sur la mission » et le cloisonnement restent appliqués EN PLUS par la garde / les ACL BC-08.
/// </summary>
public static class MissionCommandPolicy
{
    private static readonly AuthorizationMatrix Matrix = AuthorizationMatrix.Default();

    /// <summary>US-020 : l'orchestrateur (P03) et le Support (P05) déclenchent un provisioning.</summary>
    public static bool CanProvision(Role role) => Matrix.IsPermitted(role, AccessAction.ProvisionMission);

    /// <summary>US-021 : seul l'orchestrateur (P03) déclenche une transition de cycle de vie.</summary>
    public static bool CanTransition(Role role) => Matrix.IsPermitted(role, AccessAction.TransitionMission);

    /// <summary>US-022 : P06 (logistique/RH/Finance/protocole) et P05 (support) rattachent de la logistique.</summary>
    public static bool CanAttachLogistics(Role role) => Matrix.IsPermitted(role, AccessAction.AttachLogistics);
}

/// <summary>
/// Politique de VISIBILITÉ d'une mission (US-021, R-ACC-02). Le workspace et ses vues larges sont réservés
/// au périmètre habilité ; les contenus C2/C3 ne sont lisibles que du groupe restreint (P02) plus
/// l'orchestrateur/support opérationnels (P03/P05). Le titre confidentiel n'est jamais divulgué aux autres
/// (non-fuite d'existence — géré par le service qui renvoie NotFound neutre).
///
/// Fail-safe : par défaut, les missions Public/Internal sont visibles de tout profil authentifié ; les
/// missions Confidential/HighlyConfidential sont réservées au groupe {P02, P03, P05}.
///
/// RÉCONCILIATION (DEC-0074) : la « consultation P01 prévue côté accès » désigne la consultation des
/// LIVRABLES FINAUX d'une mission livrée (US-060/US-061), gouvernée par une habilitation PAR MISSION
/// (entitlement), et NON un accès large au workspace opérationnel. Par moindre privilège, P01 (SGL, qui
/// n'utilise pas l'outil au quotidien) n'est donc PAS ajouté à ce groupe de lecture workspace : ces deux
/// couches — visibilité workspace {P02,P03,P05} vs consultation finale entitlement P01 — sont distinctes
/// et cohérentes. Aucun changement de code requis ici ; divergence tranchée et documentée.
/// </summary>
public sealed class MissionVisibilityPolicy
{
    private readonly IReadOnlySet<Role> _confidentialGroup;

    public MissionVisibilityPolicy(IReadOnlySet<Role>? confidentialGroup = null)
        => _confidentialGroup = confidentialGroup ?? new HashSet<Role>
        {
            Role.P02_SGM, Role.P03_DSG, Role.P05_Support,
        };

    /// <summary>Le rôle peut-il lire une mission de ce niveau de confidentialité ?</summary>
    public bool CanRead(Role role, ConfidentialityLevel confidentiality)
        => confidentiality < ConfidentialityLevel.Confidential || _confidentialGroup.Contains(role);
}

/// <summary>
/// Politique de validation des fichiers de logistique (US-022, SEC-REQ-27). Borne la taille et restreint
/// les types autorisés. SOURCE DE VÉRITÉ des limites d'upload côté BC-02 (data-driven, ajustable).
/// </summary>
public sealed class LogisticsFilePolicy
{
    /// <summary>Taille maximale par défaut (10 Mo) — ajustable à la configuration.</summary>
    public const long DefaultMaxBytes = 10L * 1024 * 1024;

    private static readonly HashSet<string> DefaultAllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".docx", ".xlsx", ".pptx", ".png", ".jpg", ".jpeg", ".txt", ".csv",
    };

    public long MaxBytes { get; }
    private readonly HashSet<string> _allowed;

    public LogisticsFilePolicy(long? maxBytes = null, IEnumerable<string>? allowedExtensions = null)
    {
        MaxBytes = maxBytes ?? DefaultMaxBytes;
        _allowed = allowedExtensions is null
            ? DefaultAllowedExtensions
            : new HashSet<string>(allowedExtensions, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Valide un fichier : lève <see cref="MissionValidationException"/> si taille/type non conformes.</summary>
    public void Validate(string? fileName, long sizeBytes)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            throw new MissionValidationException("file", "Nom de fichier requis.");
        if (sizeBytes <= 0)
            throw new MissionValidationException("file", "Fichier vide.");
        if (sizeBytes > MaxBytes)
            throw new MissionValidationException("file", $"Le fichier dépasse la taille maximale autorisée ({MaxBytes} octets).");

        var ext = System.IO.Path.GetExtension(fileName.Trim());
        if (string.IsNullOrEmpty(ext) || !_allowed.Contains(ext))
            throw new MissionValidationException("file", "Type de fichier non autorisé.");
    }
}
