using EDataDoc.Modules.SignOff.Domain;

namespace EDataDoc.Modules.SignOff.Application.Ports;

/// <summary>
/// Persistance de la **configuration de profondeur** du Sign-off par portée (type de document /
/// mission) — US-092. Adaptateur réel = EF Core (post-scaffold) ; store en mémoire pour la tranche.
///
/// À défaut de configuration explicite pour une portée, le défaut **mono-étape** s'applique
/// (« workflow le plus simple possible ») : voir <see cref="SignOffDepthConfiguration.DefaultSingleStep"/>.
/// </summary>
public interface ISignOffConfigurationStore
{
    /// <summary>Configuration explicite pour la portée, ou null si non réglée (⇒ défaut mono-étape).</summary>
    Task<SignOffDepthConfiguration?> GetAsync(string scopeKey, CancellationToken cancellationToken = default);

    /// <summary>Enregistre (remplace) la configuration d'une portée. La validation &gt;= 1 est portée par le domaine.</summary>
    Task SaveAsync(SignOffDepthConfiguration configuration, CancellationToken cancellationToken = default);
}
