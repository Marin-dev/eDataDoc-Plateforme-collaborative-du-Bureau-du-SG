namespace EDataDoc.Api.Options;

/// <summary>
/// Classes d'Options typées du host (ADR-012 §5, seam @developpeur ↔ @devops).
///
/// Ce sont les CLÉS DE CONFIGURATION que @devops câblera par environnement (Key Vault, App Service
/// settings, IaC Bicep). Le host se contente de les LIRE ; aucune valeur secrète n'est committée ici
/// (les fichiers appsettings ne portent que des valeurs NON-production sûres).
///
/// Les intégrations externes (Azure SQL, Graph/M365, Defender, App Insights, Entra) sont exprimées
/// comme options + adaptateurs seam : elles ne référencent AUCUN package non restauré (ADR-012 contexte
/// packages). @devops fournit l'implémentation runtime derrière la config.
/// </summary>
public sealed class PersistenceOptions
{
    public const string SectionName = "Persistence";

    /// <summary>Fournisseur de persistance : <c>SqlServer</c> | <c>Sqlite</c> | <c>InMemory</c>.</summary>
    public string Provider { get; set; } = "InMemory";

    /// <summary>Chaîne de connexion Azure SQL (production) / SQLite. Renseignée par @devops (Key Vault).</summary>
    public string? ConnectionString { get; set; }
}

/// <summary>Clé de configuration explicite de l'environnement (barrière A-SIM — ADR-012 §4).</summary>
public sealed class EnvironmentOptions
{
    public const string SectionName = "Edatadoc";

    /// <summary>
    /// Valeur de <c>EDATADOC_ENVIRONMENT</c> : <c>Production</c> | <c>NonProduction</c>.
    /// Toute autre valeur (ou absence) résout <c>Unknown</c> — fail-closed (SEC-REQ-02).
    /// </summary>
    public string? Environment { get; set; }
}

/// <summary>
/// Options de la passerelle M365 / Microsoft Graph (ADR-005/012). SEAM @devops runtime : le SDK Graph
/// n'est PAS référencé en package ici (aucun restore réseau). @devops fournit l'adaptateur réel
/// (Managed Identity + Key Vault, permissions Sites.Selected least-privilege) derrière ces options.
/// </summary>
public sealed class M365GraphOptions
{
    public const string SectionName = "M365Graph";

    /// <summary>Tenant Entra (app registration Graph). Renseigné par @devops.</summary>
    public string? TenantId { get; set; }

    /// <summary>Client/app id de l'application (Managed Identity au runtime).</summary>
    public string? ClientId { get; set; }

    /// <summary>
    /// ADR-038 (POC) : secret client de l'app registration, pour le flux client-credentials app-only sur un
    /// tenant de TEST. Renseigné par @devops (Key Vault / app settings) ou en local via <c>secret.txt</c> —
    /// JAMAIS committé. En cible durcie, Managed Identity remplace ce secret (aucun secret stocké).
    /// </summary>
    public string? ClientSecret { get; set; }

    /// <summary>Autorité Entra pour l'obtention du token (par défaut le cloud commercial).</summary>
    public string AuthorityBaseUrl { get; set; } = "https://login.microsoftonline.com";

    /// <summary>Endpoint Graph de base (par défaut le cloud commercial).</summary>
    public string GraphBaseUrl { get; set; } = "https://graph.microsoft.com/v1.0";

    /// <summary>Site/bibliothèque SharePoint cible (résidence M365, aucune donnée ne sort — DEC-0022).</summary>
    public string? SitesSelectedScopeId { get; set; }

    /// <summary>
    /// ADR-038 : vrai quand tous les champs requis pour l'adaptateur Graph RÉEL sont présents. Sinon le host
    /// bascule sur la passerelle SIMULÉE (le POC tourne sans tenant). Aucune décision de sécurité ici.
    /// </summary>
    public bool IsGraphConfigured =>
        !string.IsNullOrWhiteSpace(TenantId)
        && !string.IsNullOrWhiteSpace(ClientId)
        && !string.IsNullOrWhiteSpace(ClientSecret)
        && !string.IsNullOrWhiteSpace(SitesSelectedScopeId);
}

/// <summary>
/// Options de Microsoft Defender for Office 365 — Safe Attachments (ADR-012 §3, DEC-0053). SEAM @devops :
/// la politique est OPÉRÉE côté tenant (admin Defender/M365) ; le port applicatif reste inchangé. Aucun
/// package n'est référencé.
/// </summary>
public sealed class DefenderSafeAttachmentsOptions
{
    public const string SectionName = "DefenderSafeAttachments";

    /// <summary>Bibliothèque de staging/quarantaine où Defender analyse avant release.</summary>
    public string? QuarantineLibraryId { get; set; }

    /// <summary>Active le pré-contrôle synchrone MIME/extension/taille (premier filtre, toujours vrai au MVP).</summary>
    public bool PreCheckEnabled { get; set; } = true;
}

/// <summary>
/// Options Application Insights (ADR-011). SEAM @devops : le SDK App Insights n'est PAS référencé en
/// package (aucun restore réseau). @devops branche l'exporter/agent au runtime derrière cette clé.
/// </summary>
public sealed class TelemetryOptions
{
    public const string SectionName = "Telemetry";

    /// <summary>Chaîne de connexion App Insights (Key Vault). Vide = pas d'export (dev local).</summary>
    public string? ApplicationInsightsConnectionString { get; set; }
}

/// <summary>
/// Options Entra ID (ADR-010, post-MVP). SEAM @devops : Microsoft.Identity.Web n'est PAS référencé en
/// package. Au MVP l'auth est simulée (BC-08) et confinée hors production par la barrière A-SIM.
/// </summary>
public sealed class EntraIdOptions
{
    public const string SectionName = "EntraId";

    public string? Authority { get; set; }
    public string? ClientId { get; set; }
    public string? Audience { get; set; }
}
