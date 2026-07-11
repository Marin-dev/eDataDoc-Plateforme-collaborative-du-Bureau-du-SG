namespace EDataDoc.Modules.SignOff.Application.Ports;

/// <summary>
/// Source d'horodatage **serveur de confiance** (SEC-REQ-17). Toute décision d'approbation et
/// toute entrée d'audit sont estampillées via ce port ; aucun horodatage client n'est accepté (AB-09).
/// Défini localement pour garder le module BC-05 auto-contenu (pas de dépendance de compilation
/// vers un autre BC) — l'adaptateur réel partage l'horloge serveur du monolithe.
/// </summary>
public interface IServerClock
{
    DateTimeOffset UtcNow { get; }
}
