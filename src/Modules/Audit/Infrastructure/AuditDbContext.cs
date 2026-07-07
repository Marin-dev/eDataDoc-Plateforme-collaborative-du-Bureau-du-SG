using EDataDoc.Modules.Audit.Domain;
using Microsoft.EntityFrameworkCore;

namespace EDataDoc.Modules.Audit.Infrastructure;

/// <summary>
/// Contexte EF Core du schéma <c>audit</c> (append-only).
///
/// Renforcement SEC-REQ-15 / AB-11 (append-only) — défense en profondeur :
/// <list type="bullet">
///   <item>Index unique sur <c>IdempotencyKey</c> ⇒ exactly-once (RT-03).</item>
///   <item><see cref="SaveChangesAsync"/> **refuse** toute entrée <c>Modified</c> ou
///     <c>Deleted</c> sur <see cref="AuditEventRecord"/> : le code ne peut ni altérer ni
///     supprimer une entrée existante.</item>
/// </list>
/// En production, cette garantie est doublée au niveau base (droits SQL INSERT-only + trigger
/// bloquant UPDATE/DELETE) — cf. impl note et @devops.
/// </summary>
public sealed class AuditDbContext : DbContext
{
    public const string Schema = "audit";

    public AuditDbContext(DbContextOptions<AuditDbContext> options) : base(options)
    {
    }

    public DbSet<AuditEventRecord> AuditEvents => Set<AuditEventRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<AuditEventRecord>();
        entity.ToTable("audit_event", Schema);

        // Clé de surrogate = séquence d'insertion générée par le store (IDENTITY / rowid).
        // Elle fournit un ordre de lecture déterministe et monotone (tri du ledger), portable
        // entre Azure SQL et SQLite — contrairement à un ORDER BY DateTimeOffset non traduisible
        // par le provider SQLite. EventId reste la clé métier immuable (clé alternative unique).
        entity.HasKey(e => e.Sequence);
        entity.Property(e => e.Sequence).ValueGeneratedOnAdd();
        entity.HasAlternateKey(e => e.EventId);

        // Exactly-once : deux tentatives d'écriture d'un même événement significatif
        // ne peuvent produire qu'une seule ligne (R-AUD-01, RT-03).
        entity.HasIndex(e => e.IdempotencyKey).IsUnique();

        entity.Property(e => e.IdempotencyKey).HasMaxLength(256).IsRequired();
        entity.Property(e => e.EventTypeCode).HasMaxLength(128).IsRequired();
        entity.Property(e => e.ActorId).HasMaxLength(256).IsRequired();
        entity.Property(e => e.ActorRole).HasMaxLength(64).IsRequired();
        entity.Property(e => e.ActorDisplayName).HasMaxLength(256);
        entity.Property(e => e.TargetType).HasMaxLength(128).IsRequired();
        entity.Property(e => e.TargetId).HasMaxLength(256).IsRequired();
        entity.Property(e => e.Version).HasMaxLength(64);
        entity.Property(e => e.Summary).HasMaxLength(AuditEvent.MaxSummaryLength).IsRequired();
        entity.Property(e => e.OccurredAt).IsRequired();
        entity.Property(e => e.RecordedAt).IsRequired();

        // Index de lecture par périmètre (mission / cible).
        entity.HasIndex(e => new { e.TargetType, e.TargetId });

        base.OnModelCreating(modelBuilder);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        GuardAppendOnly();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        GuardAppendOnly();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>
    /// Refuse toute tentative de modification/suppression d'une entrée d'audit (SEC-REQ-15 / AB-11).
    /// Seuls les ajouts (<c>Added</c>) sont autorisés.
    /// </summary>
    private void GuardAppendOnly()
    {
        foreach (var entry in ChangeTracker.Entries<AuditEventRecord>())
        {
            if (entry.State is EntityState.Modified or EntityState.Deleted)
            {
                throw new InvalidOperationException(
                    "Le journal d'audit est append-only : modification ou suppression d'une entrée interdite (SEC-REQ-15 / AB-11).");
            }
        }
    }
}
