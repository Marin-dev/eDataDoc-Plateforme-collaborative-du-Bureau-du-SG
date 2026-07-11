using EDataDoc.Modules.SignOff.Application.Ports;

namespace EDataDoc.Modules.SignOff.Infrastructure;

/// <summary>Horloge serveur réelle (UTC). En production, partage l'horloge du monolithe.</summary>
public sealed class SystemServerClock : IServerClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
