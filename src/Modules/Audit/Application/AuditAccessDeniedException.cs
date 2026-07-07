namespace EDataDoc.Modules.Audit.Application;

/// <summary>
/// Levée quand un contexte non habilité tente de lire le journal d'audit. Mappée en HTTP 403
/// par l'API **sans révéler** l'existence ou le contenu des entrées (US-004, état
/// « Permission refusée »).
/// </summary>
public sealed class AuditAccessDeniedException : Exception
{
    public AuditAccessDeniedException()
        : base("Accès au journal d'audit refusé.")
    {
    }
}
