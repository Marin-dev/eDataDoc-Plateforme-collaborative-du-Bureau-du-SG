using Edatadoc.Access.Application;
using EDataDoc.Modules.Notifications.Application;
using EDataDoc.Modules.Notifications.Application.Ports;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EDataDoc.Modules.Notifications.Infrastructure;

/// <summary>
/// Câblage DI du module BC-09 (Notifications). Auto-contenu : n'enregistre QUE les services du module.
///
/// POINTS D'INTÉGRATION (contrats possédés par d'autres lanes — NON réécrits ici) :
/// <list type="bullet">
///   <item><see cref="IConfidentialityPolicyStore"/> et <see cref="IClock"/> proviennent de BC-08
///     (Access) : enregistrés en <c>TryAdd</c> pour ne pas écraser le câblage transverse existant.</item>
///   <item><see cref="INotificationReaderProfileProvider"/> (résolution du profil du lecteur depuis
///     la session) est fourni par la composition BC-08 : il n'est PAS enregistré ici.</item>
/// </list>
/// </summary>
public static class NotificationsModuleExtensions
{
    /// <summary>Enregistre le module Notifications avec le provider SQL Server (Azure SQL) et l'adaptateur EF.</summary>
    public static IServiceCollection AddNotificationsModule(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<NotificationsDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", NotificationsDbContext.Schema)));

        services.AddScoped<INotificationStore, EfNotificationStore>();
        return services.AddNotificationsModuleCore();
    }

    /// <summary>
    /// Enregistre les services applicatifs du module (hors store/DbContext). Réutilisé par le MVP
    /// in-memory et les tests, qui fournissent leur propre <see cref="INotificationStore"/>.
    /// </summary>
    public static IServiceCollection AddNotificationsModuleCore(this IServiceCollection services)
    {
        // Primitives partagées BC-08 : ne pas écraser une éventuelle registration transverse.
        services.TryAddSingleton<IClock, SystemClock>();

        services.TryAddScoped<INotificationReadPolicy, ScopePermissionNotificationReadPolicy>();
        services.AddScoped<NotificationEmitter>();
        services.AddScoped<NotificationCenterReader>();
        services.AddScoped<MarkNotificationReadService>();
        return services;
    }

    /// <summary>Variante MVP : store in-memory (sans base), utile hors Azure SQL et pour les démonstrations.</summary>
    public static IServiceCollection AddNotificationsModuleInMemory(this IServiceCollection services)
    {
        services.TryAddSingleton<INotificationStore, InMemoryNotificationStore>();
        return services.AddNotificationsModuleCore();
    }
}
