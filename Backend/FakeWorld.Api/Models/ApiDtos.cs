using System.Text.Json;

namespace FakeWorld.Api.Models;

public sealed class PlayerProgressPayload
{
    public string PlayerId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = "Explorer";
    public string OutfitColorHex { get; set; } = "#38B6FF";
    public int Level { get; set; } = 1;
    public int Xp { get; set; }
    public long Coins { get; set; } = 250;
    public string CurrentCityId { get; set; } = "hanoi";
    public JsonElement ProgressJson { get; set; }
}

public sealed class NpcAdminUpsertRequest
{
    public string Id { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string CityId { get; set; } = "hanoi";
    public string? HomeCityId { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsCelebritySlot { get; set; }
    public bool UsesAuthorizedLikeness { get; set; }
    public string LicensingStatus { get; set; } = "OriginalAsset";
    public string? BiographicalSource { get; set; }
    public string LastVerifiedDate { get; set; } = "2026-12-07";
    public string? LocationDisclaimer { get; set; }
    public JsonElement ConfigJson { get; set; }
}

public sealed class ModerationReportRequest
{
    public string ReporterPlayerId { get; set; } = string.Empty;
    public string? ReportedPlayerId { get; set; }
    public string Category { get; set; } = "chat";
    public string? MessageExcerpt { get; set; }
    public string? Details { get; set; }
}
