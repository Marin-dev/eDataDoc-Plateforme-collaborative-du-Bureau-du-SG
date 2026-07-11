using EDataDoc.Modules.Audit.Application;
using EDataDoc.Modules.Audit.Application.Ports;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EDataDoc.Modules.Audit.Infrastructure;

/// <summary>
/// Câblage DI du module BC-10 (Audit). Auto-contenu : n'enregistre QUE les services du module.
///
/// POINT D'INTÉGRATION : <see cref="IAuditReadAuthorization"/> n'est PAS enregistré ici — il est
/// fourni par BC-08 (garde d'accès, US-003) au câblage transverse du monolithe. Ce module ne
/// réécrit pas la garde d'accès ; il en dépend.
/// </summary>
public static class AuditModuleExtensions
{
    /// <summary>Enregistre le module Audit avec le provider SQL Server (Azure SQL).</summary>
    public static IServiceCollection AddAuditModule(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AuditDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", AuditDbContext.Schema)));

        return services.AddAuditModuleCore();
    }

    /// <summary>
    /// Enregistre les services applicatifs/infra du module (hors DbContext). Réutilisé par les
    /// tests, qui fournissent leur propre configuration de <see cref="AuditDbContext"/>.
    /// </summary>
    public static IServiceCollection AddAuditModuleCore(this IServiceCollection services)
    {
        services.AddScoped<IAuditTrailStore, EfAuditTrailStore>();
        services.AddSingleton<IServerClock, SystemServerClock>();
        services.AddScoped<AuditEventRecorder>();
        services.AddScoped<AuditTrailReader>();
        return services;
    }
}
