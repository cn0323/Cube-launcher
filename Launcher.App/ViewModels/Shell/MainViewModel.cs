/*
 * Cube Launcher
 * Copyright (C) 2026 重念
 *
 * This program is free software: you can redistribute it and/or modify
 * it under the terms of the GNU General Public License as published by
 * the Free Software Foundation, version 3.
 *
 * This program is distributed in the hope that it will be useful,
 * but WITHOUT ANY WARRANTY; without even the implied warranty of
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
 * GNU General Public License for more details.
 *
 * You should have received a copy of the GNU General Public License
 * along with this program. If not, see <https://www.gnu.org/licenses/>.
 *
 * SPDX-License-Identifier: GPL-3.0-only
 */

using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Launcher.App.Models;
using Launcher.App.Resources;
using Launcher.App.Services;
using Launcher.App.ViewModels.Ai;
using Launcher.App.ViewModels.Multiplayer;
using Launcher.App.ViewModels.Resources;
using Launcher.App.ViewModels.Settings;
using Launcher.Application.Services;
using Launcher.Domain.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Launcher.App.ViewModels.Shell;

/// <summary>
/// 管理主窗口导航、全局对话框和浮动消息，并通过会话协调器连接各功能页面。
/// </summary>
public sealed partial class MainViewModel : ObservableObject
{
    // Shell 只拥有跨页面 UI 状态，实例、下载、账户和设置业务仍由各自 ViewModel/Service 负责。
    private static readonly TimeSpan FloatingMessageDuration = TimeSpan.FromSeconds(2.2);

    private readonly ISettingsService settingsService;
    private readonly IThemeService themeService;
    private readonly LauncherSessionCoordinator sessionCoordinator;
    private readonly IWindowService windowService;
    private readonly IUiDispatcher uiDispatcher;
    private readonly ILogger<MainViewModel> logger;
    private bool hasPrimedSettings;
    private bool hasInitialized;
    private bool isCloseConfirmed;
    private CancellationTokenSource? floatingMessageHideCancellation;
    private GameInstance? pendingJavaRequirementInstance;

    [ObservableProperty]
    private LauncherSettings settings = new();

    [ObservableProperty]
    private string currentPage = NavigationCatalog.HomePage;

    [ObservableProperty]
    private bool isMenuExpanded;

    /// <summary>当前节日（节日期间非空），驱动节日菜单入口与主题。</summary>
    public FestivalInfo? CurrentFestival => themeService.CurrentFestival;

    public bool HasFestival => CurrentFestival is not null;

    /// <summary>春节彩蛋（春联、木鱼皮肤）是否显示。</summary>
    public bool IsSpringFestival => CurrentFestival?.Id == "springfestival";

    /// <summary>木鱼功德计数，敲一下加一。</summary>
    [ObservableProperty]
    private int woodenFishMerit;

    [ObservableProperty]
    private bool isFestivalMenuOpen;

    public string FestivalMenuTitle => Strings.Festival_MenuTitle;

    public string FestivalNoFestivalText => Strings.Festival_NoFestival;

    /// <summary>
    /// 当前是否为浅色主题。标题栏的切换按钮据此显示太阳或月亮图标。
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ThemeToggleTooltip))]
    private bool isLightTheme;

    [ObservableProperty]
    private string statusMessage = Strings.Status_Ready;

    [ObservableProperty]
    private double progressPercent;

    [ObservableProperty]
    private string floatingMessage = string.Empty;

    [ObservableProperty]
    private bool isFloatingMessageOpen;

    [ObservableProperty]
    private bool isJavaRequirementDialogOpen;

    [ObservableProperty]
    private string javaRequirementDialogTitle = Strings.Dialog_JavaRequirementNotMetTitle;

    [ObservableProperty]
    private string javaRequirementDialogMessage = string.Empty;

    [ObservableProperty]
    private bool isJavaRequirementForceLaunchAvailable;

    [ObservableProperty]
    private bool isDownloadCloseConfirmationDialogOpen;

    public MainViewModel(
        ISettingsService settingsService,
        IThemeService themeService,
        LauncherSessionCoordinator sessionCoordinator,
        AccountPageViewModel accountPage,
        AiAssistantPageViewModel aiAssistantPage,
        DownloadPageViewModel downloadPage,
        DownloadTasksPageViewModel downloadTasksPage,
        GameSettingsPageViewModel gameSettingsPage,
        MultiplayerPageViewModel multiplayerPage,
        ResourcesPageViewModel resourcesPage,
        SettingsPageViewModel settingsPage,
        GameManagementViewModel gameManagement,
        IWindowService windowService,
        IStatusService statusService,
        IFloatingMessageService floatingMessageService,
        IUiDispatcher uiDispatcher,
        IHomePageViewModelFactory homePageFactory,
        LaunchStatusDialogViewModel launchStatusDialog,
        UserAgreementDialogViewModel userAgreementDialog,
        UserAgreementViewerViewModel userAgreementViewer,
        MinecraftDirectoryStartupRecoveryDialogViewModel minecraftDirectoryStartupRecoveryDialog,
        TerracottaAgreementDialogViewModel terracottaAgreementDialog,
        LauncherBackgroundViewModel launcherBackground,
        ILogger<MainViewModel>? logger = null)
    {
        this.settingsService = settingsService;
        this.themeService = themeService;
        this.sessionCoordinator = sessionCoordinator;
        this.windowService = windowService;
        this.uiDispatcher = uiDispatcher;
        this.logger = logger ?? NullLogger<MainViewModel>.Instance;
        AccountPage = accountPage;
        AiAssistantPage = aiAssistantPage;
        DownloadPage = downloadPage;
        DownloadTasksPage = downloadTasksPage;
        GameSettingsPage = gameSettingsPage;
        MultiplayerPage = multiplayerPage;
        ResourcesPage = resourcesPage;
        SettingsPage = settingsPage;
        GameManagement = gameManagement;
        LaunchStatusDialog = launchStatusDialog;
        UserAgreementDialog = userAgreementDialog;
        UserAgreementViewer = userAgreementViewer;
        MinecraftDirectoryStartupRecoveryDialog = minecraftDirectoryStartupRecoveryDialog;
        TerracottaAgreementDialog = terracottaAgreementDialog;
        LauncherBackground = launcherBackground;
        HomePage = homePageFactory.Create(
            AccountPage,
            percent => ProgressPercent = percent,
            sessionCoordinator.SelectLaunchInstanceAsync,
            sessionCoordinator.SetHomeLaunchMenuPinnedAsync,
            OpenGameSettingsForInstanceAsync,
            NavigateToAccountPage,
            NavigateToPage);
        sessionCoordinator.Attach(HomePage);
        sessionCoordinator.NavigationRequested += SessionCoordinator_NavigationRequested;
        sessionCoordinator.ProgressChanged += progress => ProgressPercent = progress;
        HomePage.JavaRequirementNotMet += HomePage_JavaRequirementNotMet;
        HomePage.LaunchFailureReported += HomePage_LaunchFailureReported;
        HomePage.LaunchActivityChanged += HomePage_LaunchActivityChanged;
        GameSettingsPage.LocalImportRequested += GameSettingsPage_LocalImportRequested;
        GameSettingsPage.ResourceProjectDetailsRequested += GameSettingsPage_ResourceProjectDetailsRequested;
        GameSettingsPage.MinecraftDirectorySwitchRequested += GameSettingsPage_MinecraftDirectorySwitchRequested;

        themeService.EffectiveThemeChanged += (_, _) => UpdateThemeToggleState();
        themeService.FestivalChanged += (_, _) => RefreshFestivalState();
        UpdateThemeToggleState();

        statusService.MessageReported += message => StatusMessage = message;
        floatingMessageService.MessageRequested += ShowFloatingMessage;
        AccountPage.PropertyChanged += AccountPage_PropertyChanged;
        AccountPage.Dialog.DroppedThirdPartyAccountAdditionCompleted +=
            AccountDialog_DroppedThirdPartyAccountAdditionCompleted;

        UpdateNavigationSelection();
    }

    public AccountPageViewModel AccountPage { get; }

    public HomePageViewModel HomePage { get; }

    public AiAssistantPageViewModel AiAssistantPage { get; }

    public DownloadPageViewModel DownloadPage { get; }

    public DownloadTasksPageViewModel DownloadTasksPage { get; }

    public GameSettingsPageViewModel GameSettingsPage { get; }

    public MultiplayerPageViewModel MultiplayerPage { get; }

    public ResourcesPageViewModel ResourcesPage { get; }

    public SettingsPageViewModel SettingsPage { get; }

    public GameManagementViewModel GameManagement { get; }

    public LaunchStatusDialogViewModel LaunchStatusDialog { get; }

    public UserAgreementDialogViewModel UserAgreementDialog { get; }

    public UserAgreementViewerViewModel UserAgreementViewer { get; }

    public MinecraftDirectoryStartupRecoveryDialogViewModel MinecraftDirectoryStartupRecoveryDialog { get; }

    public TerracottaAgreementDialogViewModel TerracottaAgreementDialog { get; }

    public LauncherBackgroundViewModel LauncherBackground { get; }

    public NavigationItem DownloadTasksNavigationItem { get; } = NavigationCatalog.CreateDownloadTasksItem();

    public ObservableCollection<NavigationItem> NavigationItems { get; } = new(NavigationCatalog.CreatePrimaryItems());

    public ObservableCollection<NavigationItem> SecondaryItems { get; } = [];

    public async Task PrimeAsync(
        LauncherSettings? initialSettings = null,
        MinecraftDirectoryStartupRecoveryResult? minecraftDirectoryStartupRecovery = null)
    {
        // Prime 使用已加载设置建立首屏，完整异步初始化随后执行，缩短窗口首次可见时间。
        if (hasPrimedSettings)
            return;

        Settings = initialSettings ?? await settingsService.LoadAsync();
        MinecraftDirectoryStartupRecoveryDialog.Prime(minecraftDirectoryStartupRecovery);
        LauncherBackground.VideoVolumePercent = Settings.LauncherBackgroundVideoVolumePercent;
        LauncherBackground.ApplyEffect(Settings.LauncherBackgroundEffect, reportFailure: false);
        UserAgreementDialog.Prime(Settings);
        IsMenuExpanded = Settings.IsMenuExpanded;
        await AccountPage.PrimeAsync();
        await sessionCoordinator.PrimeAsync(Settings);
        UpdateNavigationSelection();
        UpdateAccountNavigationAvatar();
        hasPrimedSettings = true;
    }

    public Task<bool> WaitForUserAgreementDecisionAsync() => UserAgreementDialog.WaitForDecisionAsync();

    public string ThemeToggleTooltip => IsLightTheme
        ? Strings.Window_SwitchToDarkThemeTooltip
        : Strings.Window_SwitchToLightThemeTooltip;

    /// <summary>
    /// 主界面标题栏的深/浅色切换。持久化交给主题设置分区，保证两处状态一致。
    /// </summary>
    [RelayCommand]
    private void ToggleTheme()
    {
        SettingsPage.Theme.ToggleDarkLightTheme();
        UpdateThemeToggleState();
    }

    private void UpdateThemeToggleState() =>
        IsLightTheme = themeService.EffectiveTheme == global::Launcher.App.Services.EffectiveTheme.Light;

    /// <summary>节日主题在启动后应用，这里统一通知 Shell 刷新节日入口状态。</summary>
    public void RefreshFestivalState()
    {
        OnPropertyChanged(nameof(CurrentFestival));
        OnPropertyChanged(nameof(HasFestival));
        OnPropertyChanged(nameof(IsSpringFestival));
        IsFestivalMenuOpen = false;
    }

    [RelayCommand]
    private void TapWoodenFish()
    {
        WoodenFishMerit++;
    }

    [RelayCommand]
    private void ToggleFestivalMenu()
    {
        IsFestivalMenuOpen = !IsFestivalMenuOpen;
    }

    [RelayCommand]
    private void CloseFestivalMenu()
    {
        IsFestivalMenuOpen = false;
    }

    [RelayCommand]
    public async Task InitializeAsync()
    {
        // SessionCoordinator 统一初始化共享状态，Shell 不自行重复加载实例或版本目录。
        await PrimeAsync();
        MinecraftDirectoryStartupRecoveryDialog.ShowPending();
        await AccountPage.InitializeAsync();
        await sessionCoordinator.InitializeAsync();
        UpdateSecondaryItems();
        UpdateNavigationSelection();
        UpdateAccountNavigationAvatar();
        hasInitialized = true;
    }

}
