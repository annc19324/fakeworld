using Npgsql;

namespace FakeWorld.Api.Data;

/// <summary>
/// Resolves PostgreSQL connections from DATABASE_URL (including Neon URI format
/// postgresql://user:pass@host/db?sslmode=require&amp;channel_binding=require) or appsettings.
/// </summary>
public sealed class PostgresConnectionFactory
{
    private readonly string _connectionString;

    public PostgresConnectionFactory(IConfiguration configuration)
    {
        LoadDotEnvIfPresent();

        string? raw = Environment.GetEnvironmentVariable("DATABASE_URL");
        if (string.IsNullOrWhiteSpace(raw))
        {
            raw = configuration.GetConnectionString("DefaultConnection");
        }

        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new InvalidOperationException(
                "PostgreSQL connection string is missing. Set DATABASE_URL or ConnectionStrings:DefaultConnection (see .env.example).");
        }

        _connectionString = NormalizeConnectionString(raw.Trim());
    }

    public NpgsqlConnection CreateConnection() => new NpgsqlConnection(_connectionString);

    public static string NormalizeConnectionString(string input)
    {
        if (!input.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !input.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return input;
        }

        Uri uri = new Uri(input);
        string[] userInfo = uri.UserInfo.Split(':', 2);
        string username = Uri.UnescapeDataString(userInfo[0]);
        string password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;
        string database = uri.AbsolutePath.TrimStart('/');

        NpgsqlConnectionStringBuilder builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.IsDefaultPort ? 5432 : uri.Port,
            Username = username,
            Password = password,
            Database = string.IsNullOrEmpty(database) ? "neondb" : database,
            SslMode = SslMode.Require,
            Pooling = true
        };

        string query = uri.Query.TrimStart('?');
        if (!string.IsNullOrEmpty(query))
        {
            foreach (string pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] kv = pair.Split('=', 2);
                string key = kv[0].Trim().ToLowerInvariant();
                string val = kv.Length > 1 ? Uri.UnescapeDataString(kv[1].Trim()) : string.Empty;

                if (key == "sslmode" && Enum.TryParse<SslMode>(val, true, out SslMode sslMode))
                {
                    builder.SslMode = sslMode;
                }
                else if (key == "channel_binding" && Enum.TryParse<ChannelBinding>(val, true, out ChannelBinding cb))
                {
                    builder.ChannelBinding = cb;
                }
            }
        }

        return builder.ConnectionString;
    }

    private static void LoadDotEnvIfPresent()
    {
        string envPath = Path.Combine(Directory.GetCurrentDirectory(), ".env");
        if (!File.Exists(envPath))
        {
            return;
        }

        foreach (string line in File.ReadAllLines(envPath))
        {
            string trimmed = line.Trim();
            if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith('#'))
            {
                continue;
            }

            int idx = trimmed.IndexOf('=');
            if (idx <= 0)
            {
                continue;
            }

            string key = trimmed[..idx].Trim();
            string val = trimmed[(idx + 1)..].Trim().Trim('"');
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
            {
                Environment.SetEnvironmentVariable(key, val);
            }
        }
    }
}
