using System.Text.Json.Serialization;

namespace CubeLauncher.Linux;

public sealed class AccountInfo
{
    public string Name { get; set; } = string.Empty;
    public string Uuid { get; set; } = string.Empty;
    public string Type { get; set; } = "离线";
}

public sealed class LauncherSettings
{
    public string SelectedAccount { get; set; } = string.Empty;
    public List<AccountInfo> Accounts { get; set; } = [];
    public string JavaPath { get; set; } = string.Empty;
    public int MemoryMb { get; set; } = 4096;
    public string MinecraftDir { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".minecraft");
    public string SelectedVersion { get; set; } = string.Empty;
    public int ResolutionWidth { get; set; } = 854;
    public int ResolutionHeight { get; set; } = 480;
    public string Theme { get; set; } = "dark";
}

public sealed class VersionEntry
{
    public string Id { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string ReleaseTime { get; set; } = string.Empty;

    [JsonIgnore]
    public string TypeLabel => Type switch
    {
        "release" => "正式版",
        "snapshot" => "快照",
        "old_beta" => "旧测试版",
        "old_alpha" => "旧 Alpha",
        _ => Type
    };

    [JsonIgnore]
    public string ReleaseDisplay => DateTime.TryParse(ReleaseTime, out var dt)
        ? dt.ToLocalTime().ToString("yyyy-MM-dd")
        : ReleaseTime;

    [JsonIgnore]
    public string Subtitle => $"{TypeLabel} · {ReleaseDisplay}";
}

public sealed class ChatMessage
{
    public string Role { get; init; } = "assistant";
    public string Content { get; init; } = string.Empty;
    public string Display => (Role == "user" ? "你：" : "Cubi：") + Content;
}

public sealed record ProgressInfo(string Message, double? Percent);
