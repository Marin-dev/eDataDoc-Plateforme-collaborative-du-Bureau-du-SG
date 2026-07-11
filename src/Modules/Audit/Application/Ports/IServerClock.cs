namespace EDataDoc.Modules.Audit.Application.Ports;

/// <summary>
/// Source d'horodatage **serveur de confiance** (SEC-REQ-17). Le journal d'audit n'accepte
/// jamais un horodatage fourni par le client (AB-09) : toute entrée est estampillée via ce port.
/// </summary>
public interface IServerClock
{
    DateTimeOffset UtcNow { get; }
}
