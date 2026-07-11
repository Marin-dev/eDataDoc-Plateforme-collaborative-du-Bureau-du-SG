using EDataDoc.Modules.Notifications.Domain;
using Microsoft.EntityFrameworkCore;

namespace EDataDoc.Modules.Notifications.Infrastructure;

/// <summary>
/// Contexte EF Core du schéma <c>notifications</c> (BC-09).
///
/// Défense en profondeur :
/// <list type="bullet">
///   <item>Index unique sur <c>IdempotencyKey</c> ⇒ exactly-once : un même événement source
///     (rejeu outbox / BC-03) ne crée pas de doublon.</item>
///   <item>Index de lecture par <c>MissionId</c> (regroupement RUX6) et par audience/portée.</item>
///   <item>Longueurs bornées : les libellés restent des métadonnées (R-NOT-01), aucun contenu.</item>
/// </list>
/// Les notifications sont mutables sur le SEUL champ <c>ReadAt</c> (accusé de lecture) — le reste
/// est fixé à la création.
/// </summary>
public sealed class NotificationsDbContext : DbContext
{
    public const string Schema = "notifications";

    public NotificationsDbContext(DbContextOptions<NotificationsDbContext> options) : base(options)
    {
    }

    public DbSet<NotificationRecord> Notifications => Set<NotificationRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<NotificationRecord>();
        entity.ToTable("notification", Schema);
        entity.HasKey(e => e.NotificationId);

        // Exactly-once : anti-doublon au rejeu d'un événement source.
        entity.HasIndex(e => e.IdempotencyKey).IsUnique();

        entity.Property(e => e.IdempotencyKey).HasMaxLength(256).IsRequired();
        entity.Property(e => e.TypeCode).HasMaxLength(128).IsRequired();
        entity.Property(e => e.MissionId).HasMaxLength(256).IsRequired();
        entity.Property(e => e.MissionLabel).HasMaxLength(MissionReference.MaxLabelLength).IsRequired();
        entity.Property(e => e.BoundedContext).HasMaxLength(32).IsRequired();
        entity.Property(e => e.OwnerDepartment).HasMaxLength(64);
        entity.Property(e => e.RecipientProfileId).HasMaxLength(256);
        entity.Property(e => e.Confidentiality).HasConversion<int>().IsRequired();
        entity.Property(e => e.OccurredAt).IsRequired();
        entity.Property(e => e.CreatedAt).IsRequired();

        // Regroupement / lecture par mission (RUX6) et par audience de portée.
        entity.HasIndex(e => e.MissionId);
        entity.HasIndex(e => new { e.OwnerDepartment, e.RecipientProfileId });

        base.OnModelCreating(modelBuilder);
    }
}
