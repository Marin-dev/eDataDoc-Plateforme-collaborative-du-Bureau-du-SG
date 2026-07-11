namespace EDataDoc.Modules.Audit.Domain;

/// <summary>
/// Levée quand une entrée d'audit candidate viole une règle de validation du domaine
/// (champ obligatoire manquant, type inconnu, contenu potentiellement sensible dans les
/// métadonnées). Support de SEC-REQ-18 (pas de secret/C3) et de la validation des entrées (US-004).
/// </summary>
public sealed class AuditValidationException : Exception
{
    public AuditValidationException(string message) : base(message)
    {
    }
}
