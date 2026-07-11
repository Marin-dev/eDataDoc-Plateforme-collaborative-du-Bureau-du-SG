using EDataDoc.Modules.Audit.Application.Ports;

namespace EDataDoc.Modules.Audit.Infrastructure;

/// <summary>Horloge serveur de confiance (SEC-REQ-17) : horodatage UTC non falsifiable par le client.</summary>
public sealed class SystemServerClock : IServerClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
