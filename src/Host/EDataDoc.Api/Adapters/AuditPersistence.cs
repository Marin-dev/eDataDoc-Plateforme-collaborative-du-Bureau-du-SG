using EDataDoc.Api.Options;
using EDataDoc.Modules.Audit.Application.Ports;
using EDataDoc.Modules.Audit.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EDataDoc.Api.Adapters;

/// <summary>
/// Sélecteur de PERSISTANCE du sink d'audit BC-10 par configuration (ADR-012 §7, <c>Persistence:Provider</c>).
///
/// <list type="bullet">
///   <item><b>SqlServer</b> (Azure SQL) — CIBLE DE PRODUCTION (ADR-004). Append-only + droits insert-only
///     côté base (renforcés par @devops). Migration initiale du schéma <c>audit</c> : voir
///     <see cref="AuditDesignTimeDbContextFactory"/> (reste à générer, <c>dotnet ef</c> indisponible hors-ligne).</item>
///   <item><b>Sqlite</b> — NonProduction/local : EF Core RÉEL (append-only exercé) sur une base fichier/mémoire,
///     sans ressource cloud.</item>
///   <item><b>InMemory</b> (défaut NonProduction) — Sqlite en mémoire partagée (connexion maintenue ouverte),
///     pour que <c>dotnet run</c> démarre sans base externe tout en conservant le vrai <c>EfAuditTrailStore</c>.</item>
/// </list>
/// </summary>
public static class AuditPersistence
{
    /// <summary>
    /// Enregistre l'<see cref="AuditDbContext"/> et le module BC-10 selon <paramref name="options"/>.
    /// Retourne <c>true</c> si un schéma doit être créé au démarrage (Sqlite/InMemory), <c>false</c> pour
    /// SqlServer (le schéma est géré par migration @devops).
    /// </summary>
    public static bool AddAuditPersistence(this IServiceCollection services, PersistenceOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var provider = (options.Provider ?? "InMemory").Trim();

        if (string.Equals(provider, "SqlServer", StringComparison.OrdinalIgnoreCase))
        {
            var connectionString = options.ConnectionString
                ?? throw new InvalidOperationException(
                    "Persistence:ConnectionString est obligatoire pour le provider SqlServer (Azure SQL). Fourni par @devops (Key Vault).");
            services.AddDbContext<AuditDbContext>(o =>
                o.UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", AuditDbContext.Schema)));
            services.AddAuditModuleCore();
            return false; // schéma géré par migration EF Core (@devops).
        }

        if (string.Equals(provider, "Sqlite", StringComparison.OrdinalIgnoreCase))
        {
            var connectionString = options.ConnectionString ?? "Data Source=edatadoc-audit.db";
            services.AddDbContext<AuditDbContext>(o => o.UseSqlite(connectionString));
            services.AddAuditModuleCore();
            return true;
        }

        // Défaut NonProduction : Sqlite en mémoire partagée. La connexion est maintenue ouverte le temps de
        // vie du host pour que la base mémoire persiste entre requêtes (comportement SQLite in-memory).
        // Nom de source UNIQUE par conteneur (host) : chaque instance a sa PROPRE base mémoire isolée — le
        // host de production n'en crée qu'une, mais plusieurs conteneurs de test parallèles ne partagent plus
        // la même base (sinon EnsureCreated échoue « table already exists » — isolation des tests de câblage).
        var keepAlive = new SqliteConnection(
            $"DataSource=EDataDocAuditInMemory-{Guid.NewGuid():N};Mode=Memory;Cache=Shared");
        keepAlive.Open();
        services.AddSingleton(keepAlive);
        services.AddDbContext<AuditDbContext>(o => o.UseSqlite(keepAlive));
        services.AddAuditModuleCore();
        return true;
    }

    /// <summary>Crée le schéma <c>audit</c> au démarrage pour les providers non migrés (Sqlite/InMemory).</summary>
    public static void EnsureAuditSchemaCreated(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuditDbContext>();
        db.Database.EnsureCreated();
    }
}

/// <summary>
/// Fabrique design-time de l'<see cref="AuditDbContext"/> (ADR-012 §7), utilisable par <c>dotnet ef
/// migrations add</c> pour générer la migration initiale du schéma <c>audit</c> ciblant SqlServer (Azure SQL)
/// SANS démarrer le host.
///
/// NOTE PACKAGE : l'interface <c>IDesignTimeDbContextFactory&lt;T&gt;</c> vit dans le package
/// <c>Microsoft.EntityFrameworkCore.Design</c>, NON restauré hors-ligne. Pour ne pas casser le build, cette
/// fabrique n'IMPLÉMENTE PAS l'interface ici : elle expose la même signature (<see cref="CreateDbContext"/>).
/// @devops ajoutera <c>Microsoft.EntityFrameworkCore.Design</c> + <c>: IDesignTimeDbContextFactory&lt;AuditDbContext&gt;</c>
/// quand l'outillage EF est disponible, puis générera la migration <c>InitialAudit</c>. Le schéma append-only
/// et l'index d'idempotence sont déjà déclarés dans <c>AuditDbContext.OnModelCreating</c>.
///
/// RESTE À GÉNÉRER : la migration EF Core initiale n'a pas pu être produite ici (<c>dotnet-ef</c> indisponible).
/// </summary>
public sealed class AuditDesignTimeDbContextFactory
{
    public AuditDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("EDATADOC_AUDIT_CONNECTION")
            ?? "Server=(localdb)\\mssqllocaldb;Database=EDataDocAudit;Trusted_Connection=True;";
        var options = new DbContextOptionsBuilder<AuditDbContext>()
            .UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", AuditDbContext.Schema))
            .Options;
        return new AuditDbContext(options);
    }
}
