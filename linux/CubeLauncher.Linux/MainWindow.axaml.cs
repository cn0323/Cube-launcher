using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;

namespace CubeLauncher.Linux;

public partial class MainWindow : Window
{
    private readonly MinecraftService minecraft = new();
    private readonly LauncherSettings settings;
    private readonly ObservableCollection<AccountInfo> accounts = [];
    private readonly ObservableCollection<VersionEntry> visibleVersions = [];
    private readonly ObservableCollection<ChatMessage> chat = [];
    private IReadOnlyList<VersionEntry> allVersions = [];
    private VersionEntry? selectedVersion;
    private bool isBusy;
    private bool initialized;

    public MainWindow()
    {
        InitializeComponent();
        settings = SettingsStore.Load();
        foreach (var account in settings.Accounts)
            accounts.Add(account);

        AccountList.ItemsSource = accounts;
        VersionList.ItemsSource = visibleVersions;
        ChatList.ItemsSource = chat;
        Opened += MainWindow_Opened;
    }

    private async void MainWindow_Opened(object? sender, EventArgs e)
    {
        if (initialized) return;
        initialized = true;

        StartSplashAnimation();
        try
        {
            LoadSettingsIntoEditor();
            RefreshAccountList();
            UpdateEnvironmentSummary();
            UpdateHeaderForPage("首页");
            chat.Add(new ChatMessage
            {
                Role = "assistant",
                Content = "嗨，我是 Cubi，Cube Launcher 的助手。不配置模型也能直接聊：版本安装、Java、内存、Mod 排错都可以问，也可以让我报时或算算术。"
            });
            ScrollChatToEnd();

            await DetectJavaAsync();
            await LoadVersionsAsync(forceRefresh: false);
        }
        finally
        {
            await FinishSplashAsync();
        }
    }

    /* ---------------- 启动加载动画 ---------------- */

    private DispatcherTimer? splashTimer;
    private long splashStartedAt;

    private void StartSplashAnimation()
    {
        splashStartedAt = Environment.TickCount64;
        splashTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        splashTimer.Tick += (_, _) =>
        {
            var elapsed = Environment.TickCount64 - splashStartedAt;
            SplashMark.ArcAngle = elapsed / 1050.0 * 360.0 % 360.0;
            SplashText.Opacity = 0.52 + 0.48 * (0.5 + 0.5 * Math.Sin(elapsed / 650.0));
        };
        splashTimer.Start();
    }

    private async Task FinishSplashAsync()
    {
        var remaining = 1150 - (Environment.TickCount64 - splashStartedAt);
        if (remaining > 0)
            await Task.Delay((int)remaining);
        splashTimer?.Stop();
        splashTimer = null;
        SplashOverlay.Opacity = 0;
        await Task.Delay(240);
        SplashOverlay.IsVisible = false;
    }

    /* ---------------- 导航 ---------------- */

    private void ShowPage(string page, string title, string? subtitle = null)
    {
        PageHome.IsVisible = page == "home";
        PageVersions.IsVisible = page == "versions";
        PageCubi.IsVisible = page == "cubi";
        PageSettings.IsVisible = page == "settings";

        SetNavActive(NavHome, page == "home");
        SetNavActive(NavVersions, page == "versions");
        SetNavActive(NavCubi, page == "cubi");
        SetNavActive(NavSettings, page == "settings");

        HeaderTitle.Text = title;
        UpdateHeaderForPage(page, subtitle);
    }

    private void UpdateHeaderForPage(string page, string? subtitle = null)
    {
        if (subtitle is not null)
        {
            HeaderSubtitle.Text = subtitle;
            return;
        }

        var accountName = GetSelectedAccount()?.Name ?? "玩家";
        HeaderSubtitle.Text = page switch
        {
            "home" => $"你好，{accountName}，今天想玩哪个版本？",
            "versions" => "浏览、搜索并下载 Minecraft 官方版本",
            "cubi" => "离线知识模式，不配置模型也能直接聊",
            "settings" => "Java、内存与游戏目录",
            _ => string.Empty
        };
    }

    private static void SetNavActive(Button button, bool active)
    {
        button.Classes.Set("active", active);
    }

    private void NavHome_Click(object? sender, RoutedEventArgs e) => ShowPage("home", "首页");
    private void NavVersions_Click(object? sender, RoutedEventArgs e) => ShowPage("versions", "版本与下载");
    private void NavCubi_Click(object? sender, RoutedEventArgs e) => ShowPage("cubi", "Cubi 助手");
    private void NavSettings_Click(object? sender, RoutedEventArgs e) => ShowPage("settings", "设置");
    private void GoVersions_Click(object? sender, RoutedEventArgs e) => ShowPage("versions", "版本与下载");

    /* ---------------- 账户 ---------------- */

    private AccountInfo? GetSelectedAccount() =>
        accounts.FirstOrDefault(a => string.Equals(a.Name, settings.SelectedAccount, StringComparison.Ordinal))
        ?? (accounts.Count > 0 ? accounts[0] : null);

    private void RefreshAccountList()
    {
        AccountList.ItemsSource = null;
        AccountList.ItemsSource = accounts;
        var selected = GetSelectedAccount();
        AccountList.SelectedItem = selected;
        UpdateAccountChip();
    }

    private void UpdateAccountChip()
    {
        var account = GetSelectedAccount();
        var name = account?.Name ?? "未选择";
        HeaderAccountText.Text = name;
        SidebarAccountText.Text = name;
        UpdateHeaderForPage(PageHome.IsVisible ? "home" : PageVersions.IsVisible ? "versions" : PageCubi.IsVisible ? "cubi" : "settings");
    }

    private void AccountList_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (AccountList.SelectedItem is not AccountInfo account)
            return;
        if (string.Equals(settings.SelectedAccount, account.Name, StringComparison.Ordinal))
            return;

        settings.SelectedAccount = account.Name;
        settings.Accounts = accounts.ToList();
        SettingsStore.Save(settings);
        UpdateAccountChip();
    }

    private void AddAccount_Click(object? sender, RoutedEventArgs e)
    {
        var name = NewAccountBox.Text?.Trim() ?? string.Empty;
        if (name.Length == 0)
        {
            SetHomeStatus("请输入玩家名", "离线账户需要一个名字，1 ~ 16 个字符。");
            return;
        }
        if (name.Length > 16)
            name = name[..16];
        if (accounts.Any(a => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            SetHomeStatus("账户已存在", $"「{name}」已经在列表里了。");
            return;
        }

        var account = new AccountInfo { Name = name, Type = "离线", Uuid = MinecraftService.CreateOfflineUuid(name) };
        accounts.Add(account);
        settings.Accounts = accounts.ToList();
        settings.SelectedAccount = name;
        SettingsStore.Save(settings);
        NewAccountBox.Text = string.Empty;
        RefreshAccountList();
        UpdateHomeVersion();
        SetHomeStatus("已添加账户", $"离线账户「{name}」已创建并设为当前账户。");
    }

    private void DeleteAccount_Click(object? sender, RoutedEventArgs e)
    {
        if (AccountList.SelectedItem is not AccountInfo account)
            return;
        if (accounts.Count <= 1)
        {
            SetHomeStatus("无法删除", "至少要保留一个账户。");
            return;
        }

        accounts.Remove(account);
        settings.Accounts = accounts.ToList();
        settings.SelectedAccount = accounts[0].Name;
        SettingsStore.Save(settings);
        RefreshAccountList();
        UpdateHomeVersion();
        SetHomeStatus("已删除账户", $"「{account.Name}」已移除。");
    }

    /* ---------------- 版本 ---------------- */

    private async Task LoadVersionsAsync(bool forceRefresh)
    {
        VersionsHintText.Text = "正在读取版本清单…";
        try
        {
            allVersions = await minecraft.GetVersionsAsync(forceRefresh);
            ApplyVersionFilter();
            VersionsHintText.Text = $"共 {allVersions.Count} 个版本，选择后点「下载」或「下载并启动」。";
        }
        catch (Exception ex)
        {
            VersionsHintText.Text = "读取版本清单失败：" + ex.Message;
        }
    }

    private async void RefreshVersions_Click(object? sender, RoutedEventArgs e)
    {
        if (isBusy) return;
        await LoadVersionsAsync(forceRefresh: true);
    }

    private void FilterBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (!initialized) return;
        ApplyVersionFilter();
    }

    private void SearchBox_TextChanged(object? sender, TextChangedEventArgs e)
    {
        if (!initialized) return;
        ApplyVersionFilter();
    }

    private void ApplyVersionFilter()
    {
        if (allVersions.Count == 0) return;

        var filterIndex = FilterBox.SelectedIndex;
        var keyword = SearchBox.Text?.Trim() ?? string.Empty;
        IEnumerable<VersionEntry> query = allVersions;

        query = filterIndex switch
        {
            0 => query.Where(v => string.Equals(v.Type, "release", StringComparison.OrdinalIgnoreCase)),
            1 => query.Where(v => string.Equals(v.Type, "snapshot", StringComparison.OrdinalIgnoreCase)),
            _ => query
        };

        if (keyword.Length > 0)
            query = query.Where(v => v.Id.Contains(keyword, StringComparison.OrdinalIgnoreCase));

        var previousId = selectedVersion?.Id ?? settings.SelectedVersion;
        visibleVersions.Clear();
        foreach (var version in query)
            visibleVersions.Add(version);

        var target = visibleVersions.FirstOrDefault(v => string.Equals(v.Id, previousId, StringComparison.OrdinalIgnoreCase))
                     ?? visibleVersions.FirstOrDefault(v => string.Equals(v.Id, settings.SelectedVersion, StringComparison.OrdinalIgnoreCase))
                     ?? visibleVersions.FirstOrDefault();
        VersionList.SelectedItem = target;
    }

    private void VersionList_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        selectedVersion = VersionList.SelectedItem as VersionEntry;
        if (selectedVersion is null)
        {
            SelectedVersionText.Text = "未选择版本";
        }
        else
        {
            SelectedVersionText.Text = $"{selectedVersion.Id} · {selectedVersion.TypeLabel} · {selectedVersion.ReleaseDisplay}";
            if (!string.Equals(settings.SelectedVersion, selectedVersion.Id, StringComparison.Ordinal))
            {
                settings.SelectedVersion = selectedVersion.Id;
                SettingsStore.Save(settings);
            }
        }
        UpdateHomeVersion();
    }

    private void UpdateHomeVersion()
    {
        var version = selectedVersion
                      ?? allVersions.FirstOrDefault(v => string.Equals(v.Id, settings.SelectedVersion, StringComparison.Ordinal));
        if (version is null)
        {
            HomeVersionText.Text = "未选择版本";
            HomeVersionSub.Text = "到「版本与下载」里挑一个版本开始";
            return;
        }

        HomeVersionText.Text = version.Id;
        var versionDir = Path.Combine(settings.MinecraftDir, "versions", version.Id);
        var installed = File.Exists(Path.Combine(versionDir, version.Id + ".json"))
                        && File.Exists(Path.Combine(versionDir, version.Id + ".jar"));
        HomeVersionSub.Text = installed
            ? $"已下载 · {version.TypeLabel} · {version.ReleaseDisplay}"
            : $"尚未下载 · {version.TypeLabel} · {version.ReleaseDisplay}（启动时会自动下载）";
    }

    private async void DownloadVersion_Click(object? sender, RoutedEventArgs e)
    {
        var version = selectedVersion;
        if (version is null)
        {
            VersionsStatusText.Text = "先在上面的列表里选一个版本";
            return;
        }
        await InstallVersionAsync(version, launchAfter: false);
    }

    private async void InstallAndLaunch_Click(object? sender, RoutedEventArgs e)
    {
        var version = selectedVersion;
        if (version is null)
        {
            VersionsStatusText.Text = "先在上面的列表里选一个版本";
            return;
        }
        await InstallVersionAsync(version, launchAfter: true);
    }

    private async Task InstallVersionAsync(VersionEntry version, bool launchAfter)
    {
        if (isBusy) return;
        isBusy = true;
        SetButtonsEnabled(false);

        var progress = new Progress<ProgressInfo>(info =>
        {
            HomeProgress.Value = info.Percent ?? 0;
            HomeStatusText.Text = info.Message;
            HomeLogText.Text = info.Message;
            VersionsStatusText.Text = info.Message;
            SidebarStatusText.Text = info.Message.Length > 18 ? info.Message[..18] + "…" : info.Message;
        });

        try
        {
            await minecraft.InstallAsync(version, settings, progress);
            settings.SelectedVersion = version.Id;
            SettingsStore.Save(settings);
            UpdateHomeVersion();
            if (launchAfter)
            {
                await LaunchVersionCoreAsync(version, progress);
            }
            else
            {
                HomeProgress.Value = 100;
                HomeStatusText.Text = $"{version.Id} 下载完成";
                HomeLogText.Text = "文件已就绪，可以在首页点「启动游戏」。";
                VersionsStatusText.Text = $"{version.Id} 下载完成";
            }
        }
        catch (Exception ex)
        {
            HomeStatusText.Text = "操作失败";
            HomeLogText.Text = ex.Message;
            VersionsStatusText.Text = "失败：" + ex.Message;
        }
        finally
        {
            isBusy = false;
            SetButtonsEnabled(true);
        }
    }

    private async void Launch_Click(object? sender, RoutedEventArgs e)
    {
        var version = selectedVersion
                      ?? allVersions.FirstOrDefault(v => string.Equals(v.Id, settings.SelectedVersion, StringComparison.Ordinal));
        if (version is null)
        {
            ShowPage("versions", "版本与下载");
            VersionsStatusText.Text = "先在列表里选择一个版本";
            return;
        }
        await InstallVersionAsync(version, launchAfter: true);
    }

    private async Task LaunchVersionCoreAsync(VersionEntry version, IProgress<ProgressInfo> progress)
    {
        HomeStatusText.Text = $"正在启动 {version.Id}…";
        HomeProgress.Value = 100;
        var process = await minecraft.LaunchAsync(version, settings, progress, null);
        var logPath = Path.Combine(settings.MinecraftDir, "logs", $"cube-linux-{version.Id}.log");
        HomeStatusText.Text = $"{version.Id} 已启动";
        HomeLogText.Text = $"Java 进程 PID {process.Id} 已在后台运行，日志：{logPath}";
        SidebarStatusText.Text = "游戏运行中";
        process.Exited += (_, _) =>
        {
            Dispatcher.UIThread.Post(() =>
            {
                HomeStatusText.Text = $"{version.Id} 已退出（代码 {process.ExitCode}）";
                HomeLogText.Text = $"日志已保存到 {logPath}";
                SidebarStatusText.Text = "就绪";
            });
        };
    }

    private void SetButtonsEnabled(bool enabled)
    {
        HomeLaunchButton.IsEnabled = enabled;
        DownloadVersionButton.IsEnabled = enabled;
        InstallAndLaunchButton.IsEnabled = enabled;
    }

    private void SetHomeStatus(string title, string detail)
    {
        HomeStatusText.Text = title;
        HomeLogText.Text = detail;
    }

    /* ---------------- Cubi ---------------- */

    private void ChatSend_Click(object? sender, RoutedEventArgs e) => SendChat();

    private void ChatInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        SendChat();
        e.Handled = true;
    }

    private void SendChat()
    {
        var text = ChatInput.Text?.Trim() ?? string.Empty;
        if (text.Length == 0) return;
        ChatInput.Text = string.Empty;
        chat.Add(new ChatMessage { Role = "user", Content = text });
        var reply = OfflineChat.Reply(text);
        chat.Add(new ChatMessage { Role = "assistant", Content = reply });
        ScrollChatToEnd();
    }

    private void ScrollChatToEnd()
    {
        Dispatcher.UIThread.Post(() => ChatScroll.ScrollToEnd(), DispatcherPriority.Background);
    }

    /* ---------------- 设置 ---------------- */

    private void LoadSettingsIntoEditor()
    {
        JavaPathBox.Text = settings.JavaPath;
        MemoryBox.Text = settings.MemoryMb.ToString();
        MinecraftDirBox.Text = settings.MinecraftDir;
        WidthBox.Text = settings.ResolutionWidth.ToString();
        HeightBox.Text = settings.ResolutionHeight.ToString();
    }

    private void SaveSettings_Click(object? sender, RoutedEventArgs e)
    {
        var javaPath = JavaPathBox.Text?.Trim() ?? string.Empty;
        if (!int.TryParse(MemoryBox.Text?.Trim(), out var memory) || memory < 512 || memory > 131072)
        {
            SettingsStatusText.Text = "内存需为 512 ~ 131072 之间的整数";
            return;
        }
        if (!int.TryParse(WidthBox.Text?.Trim(), out var width) || width < 320 || width > 7680)
        {
            SettingsStatusText.Text = "窗口宽度需为 320 ~ 7680";
            return;
        }
        if (!int.TryParse(HeightBox.Text?.Trim(), out var height) || height < 240 || height > 4320)
        {
            SettingsStatusText.Text = "窗口高度需为 240 ~ 4320";
            return;
        }

        var dir = MinecraftDirBox.Text?.Trim() ?? string.Empty;
        if (dir.Length == 0)
        {
            SettingsStatusText.Text = "Minecraft 目录不能为空";
            return;
        }
        if (dir.StartsWith('~'))
            dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), dir.TrimStart('~', '/'));

        settings.JavaPath = javaPath;
        settings.MemoryMb = memory;
        settings.MinecraftDir = dir;
        settings.ResolutionWidth = width;
        settings.ResolutionHeight = height;
        SettingsStore.Save(settings);
        SettingsStatusText.Text = "设置已保存";
        UpdateEnvironmentSummary();
        UpdateHomeVersion();
    }

    private async void DetectJava_Click(object? sender, RoutedEventArgs e)
    {
        await DetectJavaAsync();
        SettingsStatusText.Text = "Java 检测完成";
    }

    private async Task DetectJavaAsync()
    {
        var javaPath = minecraft.ResolveJava(settings.JavaPath);
        if (string.IsNullOrWhiteSpace(javaPath))
        {
            JavaInfoText.Text = "未找到 Java。请安装 OpenJDK 17 / 21，或在设置里填写路径。";
            return;
        }
        var description = await minecraft.DescribeJavaAsync(javaPath);
        JavaInfoText.Text = $"{javaPath}\n{description}";
    }

    private void UpdateEnvironmentSummary()
    {
        MemoryInfoText.Text = $"{settings.MemoryMb} MB";
        DirInfoText.Text = settings.MinecraftDir;
        UpdateHomeVersion();
    }

    private void OpenLogs_Click(object? sender, RoutedEventArgs e)
    {
        var logsDir = Path.Combine(settings.MinecraftDir, "logs");
        try
        {
            Directory.CreateDirectory(logsDir);
            Process.Start(new ProcessStartInfo { FileName = logsDir, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            HomeLogText.Text = "无法打开日志目录：" + ex.Message;
        }
    }
}
