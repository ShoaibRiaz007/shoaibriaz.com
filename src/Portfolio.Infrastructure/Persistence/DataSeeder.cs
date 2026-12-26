using Microsoft.EntityFrameworkCore;
using Portfolio.Application.Abstractions;
using Portfolio.Domain.Entities;
using Portfolio.Domain.Services;

namespace Portfolio.Infrastructure.Persistence;

/// <summary>Admin bootstrap credentials supplied by configuration (no hardcoded fallback for the password).</summary>
public record AdminSeedOptions(string Username, string? Password);

/// <summary>Applies migrations and seeds initial content + the admin account. Idempotent.</summary>
public class DataSeeder : IDataSeeder
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly AdminSeedOptions _admin;

    public DataSeeder(AppDbContext db, IPasswordHasher hasher, AdminSeedOptions admin)
    {
        _db = db; _hasher = hasher; _admin = admin;
    }

    // Arbitrary fixed key for the advisory lock namespace used to serialize migrate+seed across
    // concurrently-starting instances. Any int64 works as long as it's stable across deployments.
    private const long MigrationLockKey = 851_203_411;

    public async Task SeedAsync(CancellationToken ct = default)
    {
        // Postgres advisory lock, held for the connection's lifetime: if two instances start at once
        // against the same database, the second blocks here instead of racing the first on DDL/seed
        // inserts. Session-scoped, so it's automatically released when the connection closes even on
        // a crash.
        var connection = _db.Database.GetDbConnection();
        await connection.OpenAsync(ct);
        try
        {
            await using (var lockCmd = connection.CreateCommand())
            {
                lockCmd.CommandText = "SELECT pg_advisory_lock(@key)";
                var param = lockCmd.CreateParameter();
                param.ParameterName = "key";
                param.Value = MigrationLockKey;
                lockCmd.Parameters.Add(param);
                await lockCmd.ExecuteNonQueryAsync(ct);
            }

            await SeedInternalAsync(ct);
        }
        finally
        {
            await using var unlockCmd = connection.CreateCommand();
            unlockCmd.CommandText = "SELECT pg_advisory_unlock(@key)";
            var param = unlockCmd.CreateParameter();
            param.ParameterName = "key";
            param.Value = MigrationLockKey;
            unlockCmd.Parameters.Add(param);
            await unlockCmd.ExecuteNonQueryAsync(CancellationToken.None);
        }
    }

    private async Task SeedInternalAsync(CancellationToken ct)
    {
        await _db.Database.MigrateAsync(ct);

        // The first run creates the admin account and the profile, so a database without either is new.
        var isNew = !await _db.AdminUsers.AnyAsync(ct) && !await _db.Bios.AnyAsync(ct);

        // ---- Admin account ----
        if (!await _db.AdminUsers.AnyAsync(ct))
        {
            if (string.IsNullOrWhiteSpace(_admin.Password))
                throw new InvalidOperationException(
                    "No admin account exists and no admin password is configured. " +
                    "Set 'Admin:Password' (user-secrets) or the 'Admin__Password' environment variable before first run.");

            _db.AdminUsers.Add(new AdminUser
            {
                Username = string.IsNullOrWhiteSpace(_admin.Username) ? "admin" : _admin.Username,
                PasswordHash = _hasher.Hash(_admin.Password),
                SecurityStamp = Guid.NewGuid().ToString("N")
            });
        }

        // Backfill stamps for accounts created before security stamps existed.
        foreach (var u in await _db.AdminUsers.Where(u => u.SecurityStamp == "").ToListAsync(ct))
            u.SecurityStamp = Guid.NewGuid().ToString("N");

        // Sample content for new databases only, decided once: an owner who empties one list later must not find the
        // sample's rows in it after a restart.
        if (isNew)
        {
            _db.Bios.Add(SeedContent.Bio());
            _db.Services.AddRange(SeedContent.Services());
            _db.Experiences.AddRange(SeedContent.Experiences());
            _db.Educations.AddRange(SeedContent.Educations());
            _db.Certifications.AddRange(SeedContent.Certifications());
            _db.Skills.AddRange(SeedContent.Skills());
            _db.Projects.AddRange(SeedContent.Projects());
            _db.Testimonials.AddRange(SeedContent.Testimonials());
            _db.Articles.AddRange(ArticleSeedData.All());
        }

        await _db.SaveChangesAsync(ct);

        // Backfill slugs on rows created before slugs existed. Nothing is seeded again after the first run,
        // so a project the admin deletes stays deleted.
        foreach (var p in await _db.Projects.Where(p => p.Slug.Trim() == "").ToListAsync(ct))
            p.Slug = SlugGenerator.Generate(p.Title);

        await _db.SaveChangesAsync(ct);
    }
}
