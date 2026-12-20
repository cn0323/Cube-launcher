using System.Text.Json;

namespace CubeLauncher.Linux;

public static class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static string ConfigDirectory
    {
        get
        {
            var xdg = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
            var root = string.IsNullOrWhiteSpace(xdg)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config")
                : xdg;
            return Path.Combine(root, "CubeLauncher");
        }
    }

    public static string SettingsPath => Path.Combine(ConfigDirectory, "linux-settings.json");

    public static LauncherSettings Load()
    {
        LauncherSettings? settings = null;
        try
        {
            if (File.Exists(SettingsPath))
                settings = JsonSerializer.Deserialize<LauncherSettings>(File.ReadAllText(SettingsPath), JsonOptions);
        }
        catch
        {
            settings = null;
        }

        settings ??= new LauncherSettings();
        settings.Accounts ??= [];
        if (settings.MemoryMb < 512) settings.MemoryMb = 4096;
        if (string.IsNullOrWhiteSpace(settings.MinecraftDir))
            settings.MinecraftDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".minecraft");
        if (settings.Accounts.Count == 0)
        {
            var name = string.IsNullOrWhiteSpace(Environment.UserName) ? "Player" : Environment.UserName;
            var account = new AccountInfo { Name = name, Type = "离线", Uuid = MinecraftService.CreateOfflineUuid(name) };
            settings.Accounts.Add(account);
            settings.SelectedAccount = name;
        }
        if (string.IsNullOrWhiteSpace(settings.SelectedAccount)
            || !settings.Accounts.Any(a => string.Equals(a.Name, settings.SelectedAccount, StringComparison.Ordinal)))
        {
            settings.SelectedAccount = settings.Accounts[0].Name;
        }
        return settings;
    }

    public static void Save(LauncherSettings settings)
    {
        try
        {
            Directory.CreateDirectory(ConfigDirectory);
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(settings, JsonOptions));
        }
        catch
        {
            // 配置保存失败不应让启动器崩溃，界面上会显示最近一次状态。
        }
    }
}
