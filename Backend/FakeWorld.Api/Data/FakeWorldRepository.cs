using System.Text.Json;
using FakeWorld.Api.Models;
using Npgsql;
using NpgsqlTypes;

namespace FakeWorld.Api.Data;

public sealed class FakeWorldRepository
{
    private readonly PostgresConnectionFactory _factory;

    public FakeWorldRepository(PostgresConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<object> CheckDatabaseHealthAsync(CancellationToken ct)
    {
        await using NpgsqlConnection conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);

        await using NpgsqlCommand cmd = new NpgsqlCommand(
            "SELECT current_database(), version(), (SELECT COUNT(*) FROM cities), (SELECT COUNT(*) FROM npc_configs), (SELECT COUNT(*) FROM quests), (SELECT COUNT(*) FROM players)",
            conn);
        await using NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(ct);
        await reader.ReadAsync(ct);

        return new
        {
            status = "ok",
            database = reader.GetString(0),
            postgresVersion = reader.GetString(1),
            counts = new
            {
                cities = reader.GetInt64(2),
                npcs = reader.GetInt64(3),
                quests = reader.GetInt64(4),
                players = reader.GetInt64(5)
            }
        };
    }

    public async Task<List<JsonElement>> GetCitiesAsync(CancellationToken ct)
    {
        List<JsonElement> results = new();
        await using NpgsqlConnection conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);

        await using NpgsqlCommand cmd = new NpgsqlCommand("SELECT config_json::text FROM cities ORDER BY release_phase ASC, city_id ASC", conn);
        await using NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            using JsonDocument doc = JsonDocument.Parse(reader.GetString(0));
            results.Add(doc.RootElement.Clone());
        }

        return results;
    }

    public async Task<List<JsonElement>> GetNpcsAsync(string? cityId, bool includeInactive, CancellationToken ct)
    {
        List<JsonElement> results = new();
        await using NpgsqlConnection conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);

        string sql = @"
            SELECT config_json::text
            FROM npc_configs
            WHERE (@cityId IS NULL OR city_id = @cityId)
              AND (@includeInactive = TRUE OR is_active = TRUE)
            ORDER BY is_celebrity_slot DESC, npc_id ASC";

        await using NpgsqlCommand cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("cityId", string.IsNullOrWhiteSpace(cityId) ? DBNull.Value : cityId);
        cmd.Parameters.AddWithValue("includeInactive", includeInactive);

        await using NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            using JsonDocument doc = JsonDocument.Parse(reader.GetString(0));
            results.Add(doc.RootElement.Clone());
        }

        return results;
    }

    public async Task UpsertNpcAsync(string npcId, NpcAdminUpsertRequest req, CancellationToken ct)
    {
        await using NpgsqlConnection conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);

        const string sql = @"
            INSERT INTO npc_configs (
                npc_id, display_name, city_id, home_city_id, is_active,
                is_celebrity_slot, uses_authorized_likeness, licensing_status,
                biographical_source, last_verified_date, location_disclaimer, config_json, updated_at
            )
            VALUES (
                @npcId, @displayName, @cityId, @homeCityId, @isActive,
                @isCelebritySlot, @usesAuthorizedLikeness, @licensingStatus,
                @biographicalSource, @lastVerifiedDate::date, @locationDisclaimer, @configJson, NOW()
            )
            ON CONFLICT (npc_id) DO UPDATE SET
                display_name = EXCLUDED.display_name,
                city_id = EXCLUDED.city_id,
                home_city_id = EXCLUDED.home_city_id,
                is_active = EXCLUDED.is_active,
                is_celebrity_slot = EXCLUDED.is_celebrity_slot,
                uses_authorized_likeness = EXCLUDED.uses_authorized_likeness,
                licensing_status = EXCLUDED.licensing_status,
                biographical_source = EXCLUDED.biographical_source,
                last_verified_date = EXCLUDED.last_verified_date,
                location_disclaimer = EXCLUDED.location_disclaimer,
                config_json = EXCLUDED.config_json,
                updated_at = NOW()";

        await using NpgsqlCommand cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("npcId", npcId);
        cmd.Parameters.AddWithValue("displayName", req.DisplayName);
        cmd.Parameters.AddWithValue("cityId", req.CityId);
        cmd.Parameters.AddWithValue("homeCityId", (object?)req.HomeCityId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("isActive", req.IsActive);
        cmd.Parameters.AddWithValue("isCelebritySlot", req.IsCelebritySlot);
        cmd.Parameters.AddWithValue("usesAuthorizedLikeness", req.UsesAuthorizedLikeness);
        cmd.Parameters.AddWithValue("licensingStatus", req.LicensingStatus);
        cmd.Parameters.AddWithValue("biographicalSource", (object?)req.BiographicalSource ?? DBNull.Value);
        cmd.Parameters.AddWithValue("lastVerifiedDate", string.IsNullOrWhiteSpace(req.LastVerifiedDate) ? DateTime.UtcNow.ToString("yyyy-MM-dd") : req.LastVerifiedDate);
        cmd.Parameters.AddWithValue("locationDisclaimer", (object?)req.LocationDisclaimer ?? DBNull.Value);
        cmd.Parameters.Add("configJson", NpgsqlDbType.Jsonb).Value = req.ConfigJson.GetRawText();

        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<List<JsonElement>> GetQuestsAsync(CancellationToken ct)
    {
        List<JsonElement> results = new();
        await using NpgsqlConnection conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);

        await using NpgsqlCommand cmd = new NpgsqlCommand("SELECT config_json::text FROM quests ORDER BY quest_id ASC", conn);
        await using NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            using JsonDocument doc = JsonDocument.Parse(reader.GetString(0));
            results.Add(doc.RootElement.Clone());
        }

        return results;
    }

    public async Task<string?> GetPlayerProgressJsonAsync(string playerId, CancellationToken ct)
    {
        await using NpgsqlConnection conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);

        await using NpgsqlCommand cmd = new NpgsqlCommand("SELECT progress_json::text FROM players WHERE player_id = @id", conn);
        cmd.Parameters.AddWithValue("id", playerId);
        object? scalar = await cmd.ExecuteScalarAsync(ct);
        return scalar as string;
    }

    public async Task UpsertPlayerProgressAsync(string playerId, string rawProgressJson, CancellationToken ct)
    {
        using JsonDocument doc = JsonDocument.Parse(rawProgressJson);
        JsonElement root = doc.RootElement;

        string displayName = root.TryGetProperty("displayName", out JsonElement dn) ? dn.GetString() ?? "Explorer" : "Explorer";
        string outfitColor = root.TryGetProperty("outfitColorHex", out JsonElement oc) ? oc.GetString() ?? "#38B6FF" : "#38B6FF";
        int level = root.TryGetProperty("level", out JsonElement lv) ? lv.GetInt32() : 1;
        int xp = root.TryGetProperty("xp", out JsonElement xpEl) ? xpEl.GetInt32() : 0;
        long coins = root.TryGetProperty("coins", out JsonElement cEl) ? cEl.GetInt64() : 250;
        string cityId = root.TryGetProperty("currentCityId", out JsonElement cityEl) ? cityEl.GetString() ?? "hanoi" : "hanoi";

        await using NpgsqlConnection conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);

        const string sql = @"
            INSERT INTO players (player_id, display_name, outfit_color_hex, level, xp, coins, current_city_id, progress_json, updated_at)
            VALUES (@id, @name, @color, @level, @xp, @coins, @city, @json, NOW())
            ON CONFLICT (player_id) DO UPDATE SET
                display_name = EXCLUDED.display_name,
                outfit_color_hex = EXCLUDED.outfit_color_hex,
                level = EXCLUDED.level,
                xp = EXCLUDED.xp,
                coins = EXCLUDED.coins,
                current_city_id = EXCLUDED.current_city_id,
                progress_json = EXCLUDED.progress_json,
                updated_at = NOW()";

        await using NpgsqlCommand cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", playerId);
        cmd.Parameters.AddWithValue("name", displayName.Length > 32 ? displayName[..32] : displayName);
        cmd.Parameters.AddWithValue("color", outfitColor);
        cmd.Parameters.AddWithValue("level", Math.Max(1, level));
        cmd.Parameters.AddWithValue("xp", Math.Max(0, xp));
        cmd.Parameters.AddWithValue("coins", Math.Max(0, coins));
        cmd.Parameters.AddWithValue("city", cityId);
        cmd.Parameters.Add("json", NpgsqlDbType.Jsonb).Value = rawProgressJson;

        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<long> CreateModerationReportAsync(ModerationReportRequest req, CancellationToken ct)
    {
        await using NpgsqlConnection conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);

        const string sql = @"
            INSERT INTO moderation_reports (reporter_player_id, reported_player_id, category, message_excerpt, details)
            VALUES (@reporter, @reported, @category, @excerpt, @details)
            RETURNING report_id";

        await using NpgsqlCommand cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("reporter", req.ReporterPlayerId);
        cmd.Parameters.AddWithValue("reported", (object?)req.ReportedPlayerId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("category", req.Category);
        cmd.Parameters.AddWithValue("excerpt", (object?)req.MessageExcerpt ?? DBNull.Value);
        cmd.Parameters.AddWithValue("details", (object?)req.Details ?? DBNull.Value);

        object? id = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToInt64(id);
    }
}
