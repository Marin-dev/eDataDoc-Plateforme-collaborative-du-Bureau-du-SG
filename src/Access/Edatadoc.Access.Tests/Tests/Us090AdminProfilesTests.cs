using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;

namespace Edatadoc.Access.Tests.Tests;

/// <summary>US-090 — Gérer les profils et rôles (least privilege).</summary>
public static class Us090AdminProfilesTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-090 — Gérer les profils et rôles (admin P07, least privilege)");

        // Scenario: Admin gère un Access Profile en moindre privilège.
        {
            var ctx = new TestContext();
            var admin = ctx.Profile("P07");
            var scope = PermissionScope.ForDepartments(Department.Of("Finance"));
            var result = ctx.Module.Administration.UpsertProfile(admin, "P04-NEW", "P04_DEPT", scope);
            t.Check("Admin crée un profil → succès", result.Success);

            ctx.Module.Profiles.TryGet("P04-NEW", out var saved);
            t.Check("Profil enregistré avec exactement le périmètre accordé",
                saved is not null && saved.Scope.Covers(Department.Of("Finance"))
                && !saved.Scope.Covers(Department.Of("HR")));
            t.Check("Action journalisée (avant/après)", ctx.Audit.Has("UpsertProfile", "Permitted"));
        }

        // Scenario: Non-admin refusé (abuse).
        {
            var ctx = new TestContext();
            var p04 = ctx.Profile("P04-A");
            var scope = PermissionScope.ForDepartments(Department.Of("Finance"));
            var result = ctx.Module.Administration.UpsertProfile(p04, "P04-HACK", "P04_DEPT", scope);
            t.Check("Non-admin → action refusée", !result.Success);
            t.Check("Aucune modification appliquée", !ctx.Module.Profiles.TryGet("P04-HACK", out _));
            t.Check("Tentative journalisée (Denied)", ctx.Audit.Has("UpsertProfile:DENIED", "Denied"));
        }

        // Scenario: Validation du modèle — rôle invalide.
        {
            var ctx = new TestContext();
            var admin = ctx.Profile("P07");
            var scope = PermissionScope.ForDepartments(Department.Of("Finance"));
            var badRole = ctx.Module.Administration.UpsertProfile(admin, "P0X", "NOT_A_ROLE", scope);
            t.Check("Rôle invalide → rejeté avec message clair", !badRole.Success && badRole.Message.Contains("invalide"));
            t.Check("Aucun profil incohérent créé", !ctx.Module.Profiles.TryGet("P0X", out _));
        }

        // Scenario: Validation du modèle — PermissionScope manquant (moindre privilège).
        {
            var ctx = new TestContext();
            var admin = ctx.Profile("P07");
            var noScope = ctx.Module.Administration.UpsertProfile(admin, "P0Y", "P04_DEPT", scope: null);
            t.Check("Portée manquante → rejetée", !noScope.Success && noScope.Message.Contains("PermissionScope"));
            t.Check("Aucun profil sans portée créé", !ctx.Module.Profiles.TryGet("P0Y", out _));
        }

        // Invariant de portée : ForDepartments vide est refusée par le domaine (R-ACC-06).
        {
            var threw = false;
            try { PermissionScope.ForDepartments(); }
            catch (ArgumentException) { threw = true; }
            t.Check("PermissionScope vide interdite (R-ACC-06)", threw);
        }
    }
}
