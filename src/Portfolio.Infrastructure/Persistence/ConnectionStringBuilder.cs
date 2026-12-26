using Microsoft.Extensions.Configuration;
using Npgsql;

namespace Portfolio.Infrastructure.Persistence;

/// <summary>Resolves the DB connection string from config/env, accepting either a postgresql:// URL or keyword form.</summary>
public static class ConnectionStringBuilder
{
    public static string Build(IConfiguration config)
    {
        var raw = Environment.GetEnvironmentVariable("DATABASE_URL")
                  ?? config.GetConnectionString("DefaultConnection")
                  ?? config["DATABASE_URL"];

        if (string.IsNullOrWhiteSpace(raw))
            throw new InvalidOperationException(
                "No database connection string configured. Set 'ConnectionStrings:DefaultConnection' (user-secrets) " +
                "or the 'DATABASE_URL' environment variable.");

        if (!raw.StartsWith("postgres://") && !raw.StartsWith("postgresql://"))
            return raw; // already in keyword form

        var uri = new Uri(raw);
        var userInfo = uri.UserInfo.Split(':', 2);

        var b = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.IsDefaultPort ? 5432 : uri.Port,
            Database = uri.AbsolutePath.TrimStart('/'),
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : "",
            SslMode = SslMode.Require,
        };
        return b.ConnectionString;
    }

    /// <summary>Stops a development run from migrating and seeding a database on another machine, which is how a
    /// copied production connection string would change the live site. Set Database:AllowRemote to true to mean it.</summary>
    public static void RequireLocalForDevelopment(string connectionString, bool isDevelopment, IConfiguration config)
    {
        if (!isDevelopment || config["Database:AllowRemote"]?.Trim().Equals("true", StringComparison.OrdinalIgnoreCase) == true) return;
        var hosts = (new NpgsqlConnectionStringBuilder(connectionString).Host ?? "").Split(',', StringSplitOptions.TrimEntries);
        var remote = hosts.FirstOrDefault(h => !IsLocal(h));
        if (remote is not null)
            throw new InvalidOperationException(
                $"The database is on '{remote}', and starting the site would migrate and seed it. Point " +
                "'ConnectionStrings:DefaultConnection' (user-secrets) at a local database, or set 'Database:AllowRemote' " +
                "to true if you really want to use this one in development.");
    }

    /// <summary>A loopback address, a socket path, or a name without a dot (a container on this machine).</summary>
    private static bool IsLocal(string host)
    {
        if (host.Length == 0 || host.StartsWith('/')) return true;
        if (host.Count(ch => ch == ':') == 1) host = host[..host.IndexOf(':')];   // host:port
        return System.Net.IPAddress.TryParse(host, out var ip) ? System.Net.IPAddress.IsLoopback(ip) : !host.Contains('.');
    }
}
