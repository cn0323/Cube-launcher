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

using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Shell;
using System.Windows.Threading;
using Launcher.App.Controls;
using Launcher.App.Diagnostics;
using Launcher.App.Models;
using Launcher.App.Resources;
using Launcher.App.Services;
using Launcher.App.Views.Account.Dialogs;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Launcher.App.Views.Shell;

/// <summary>
/// 承载主窗口级拖放、关闭握手、标题栏交互和无法用 Binding 表达的视觉树协调。
/// </summary>
public partial class MainWindow : Window
{
    // code-behind 只处理窗口/视觉树生命周期，业务决策始终委托给 MainViewModel 和页面 ViewModel。
    private static readonly TimeSpan ShutdownTimeout = TimeSpan.FromSeconds(5);

    public static readonly DependencyProperty IsMenuExpandedProperty =
        DependencyProperty.Register(nameof(IsMenuExpanded), typeof(bool), typeof(MainWindow), new PropertyMetadata(false));

    // Keep the existing binding contract while exposing a retained drawing instead of
    // making every local blur surface capture the complete window visual tree.
    public FrameworkElement LauncherPreblurredBackdropSourceElement => LauncherBackgroundVisualSource;

    private readonly NavigationMenuAnimationService navigationMenuService;
    private readonly IAccountDialogService accountDialogService;
    private readonly IFloatingMessageService floatingMessageService;
    private readonly LauncherStateSyncService stateSyncService;
    private readonly LauncherShutdownService shutdownService;
    private readonly MainWindowPlacementService windowPlacementService;
    private readonly IThemeService themeService;
    private readonly PageTransitionService pageTransitionService;
    private readonly MainViewModel viewModel;
    private readonly ILogger<MainWindow> logger;
    private IDataObject? cachedThirdPartyAccountDropData;
    private AuthlibInjectorServerDropResult cachedThirdPartyAccountDropResult;
    private bool cachedThirdPartyAccountDropBlocked;
    private DispatcherOperation? pendingDragStateReset;
    private DialogHost[]? cachedDialogHosts;
    private bool isShutdownInProgress;
    private bool isShutdownComplete;
    private readonly Stopwatch startupSplashWatch = Stopwatch.StartNew();
    private bool isStartupSplashHidden;

    public MainWindow(
        MainViewModel viewModel,
        IWindowService windowService,
        IAccountDialogService accountDialogService,
        IFloatingMessageService floatingMessageService,
        LauncherStateSyncService stateSyncService,
        LauncherShutdownService shutdownService,
        MainWindowPlacementService windowPlacementService,
        IThemeService themeService,
        ILogger<MainWindow>? logger = null)
    {
        InitializeComponent();
        StateChanged += MainWindow_StateChanged;
        UpdateWindowChromeCornerRadius();
        this.viewModel = viewModel;
        this.accountDialogService = accountDialogService;
        this.floatingMessageService = floatingMessageService;
        this.stateSyncService = stateSyncService;
        this.shutdownService = shutdownService;
        this.windowPlacementService = windowPlacementService;
        this.themeService = themeService;
        this.logger = logger ?? NullLogger<MainWindow>.Instance;
        navigationMenuService = new NavigationMenuAnimationService(MenuColumn);
        pageTransitionService = new PageTransitionService(Dispatcher, ResolvePageRoot, viewModel.CurrentPage);

        DataContext = viewModel;
        windowService.Attach(this);
        var addAccountDialogView = AddAccountDialogHost.DialogContent as AddAccountDialogView
            ?? throw new InvalidOperationException("The add-account dialog content is not initialized.");
        accountDialogService.Attach(
            viewModel.AccountPage,
            AddAccountDialogHost,
            addAccountDialogView,
            DeleteAccountDialogHost,
            RenameAccountDialogHost,
            SkinModelDialogHost,
            SkinManagerDialogHost);

        viewModel.PropertyChanged += ViewModel_PropertyChanged;
        LauncherWindowBackdrop.Attach(this, themeService);
        ApplyLiquidGlassVisibility(themeService.IsLiquidGlassEnabled);
        themeService.LiquidGlassChanged += ThemeService_OnLiquidGlassChanged;
        MaximizedWindowWorkArea.Attach(this);
        NativeCaptionButtons.Hide(this);
        Loaded += MainWindow_Loaded;
        Closing += Window_OnClosing;
        Closed += (_, _) =>
        {
            themeService.LiquidGlassChanged -= ThemeService_OnLiquidGlassChanged;
            stateSyncService.Stop();
        };
    }

    private void ThemeService_OnLiquidGlassChanged(object? sender, LiquidGlassChangedEventArgs e) =>
        ApplyLiquidGlassVisibility(e.IsEnabled);

    private void ApplyLiquidGlassVisibility(bool isEnabled)
    {
        // 关闭时收起覆盖层：控件在不可见时会停止刷新循环，不再占用渲染线程。
        LiquidGlassLayer.Visibility = isEnabled ? Visibility.Visible : Visibility.Collapsed;
        ApplyBackdropBlur(isEnabled);
    }

    /// <summary>
    /// 全局背景模糊：开启液态玻璃后，壁纸先被高斯模糊再垫在下面，面板看起来才像磨砂玻璃；
    /// 模糊半径会缓慢呼吸，静止画面也有“活着”的质感。
    /// </summary>
    private void ApplyBackdropBlur(bool isEnabled)
    {
        if (BackdropBlurHost is null)
            return;

        if (!isEnabled)
        {
            if (BackdropBlurHost.Effect is BlurEffect previous)
            {
                previous.BeginAnimation(BlurEffect.RadiusProperty, null);
                BackdropBlurHost.Effect = null;
            }

            return;
        }

        if (BackdropBlurHost.Effect is not BlurEffect effect)
        {
            effect = new BlurEffect
            {
                KernelType = KernelType.Gaussian,
                RenderingBias = RenderingBias.Performance,
                Radius = 0
            };
            BackdropBlurHost.Effect = effect;
        }

        var settle = new DoubleAnimation(0, 22, TimeSpan.FromMilliseconds(520))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        settle.Completed += (_, _) => StartBackdropPulse(effect);
        effect.BeginAnimation(BlurEffect.RadiusProperty, settle);
    }

    private static void StartBackdropPulse(BlurEffect effect)
    {
        var pulse = new DoubleAnimation(22, 26, TimeSpan.FromSeconds(4.5))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        effect.BeginAnimation(BlurEffect.RadiusProperty, pulse);
    }

    public bool IsMenuExpanded
    {
        get => (bool)GetValue(IsMenuExpandedProperty);
        set => SetValue(IsMenuExpandedProperty, value);
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not MainViewModel viewModel)
            return;

        if (e.PropertyName == nameof(MainViewModel.CurrentPage))
        {
            pageTransitionService.MoveTo(viewModel.CurrentPage);
            return;
        }

        if (e.PropertyName == nameof(MainViewModel.IsMenuExpanded))
        {
            IsMenuExpanded = viewModel.IsMenuExpanded;
            navigationMenuService.AnimateExpanded(IsMenuExpanded);
        }
    }

    private void TitleBarDragArea_OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount >= 2)
        {
            ToggleWindowMaximizedState();
            e.Handled = true;
            return;
        }

        if (e.LeftButton != MouseButtonState.Pressed)
            return;

        DragMove();
        e.Handled = true;
    }

    private void ToggleWindowMaximizedState()
    {
        if (ResizeMode is ResizeMode.NoResize or ResizeMode.CanMinimize)
            return;

        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }

    private void MaximizeRestoreButton_OnClick(object sender, RoutedEventArgs e)
    {
        ToggleWindowMaximizedState();
    }

    private void MainWindow_StateChanged(object? sender, EventArgs e)
    {
        UpdateWindowChromeCornerRadius();
    }

    private void UpdateWindowChromeCornerRadius()
    {
        var chrome = WindowChrome.GetWindowChrome(this);
        if (chrome is not null)
        {
            chrome.CornerRadius = WindowState == WindowState.Maximized
                ? new CornerRadius(0)
                : new CornerRadius(8);
        }
    }

    private FrameworkElement? ResolvePageRoot(string page)
    {
        if (string.Equals(page, "Home", StringComparison.OrdinalIgnoreCase))
            return HomePageView.RootElement;

        if (string.Equals(page, "AiAssistant", StringComparison.OrdinalIgnoreCase))
            return AiAssistantView.RootElement;

        if (string.Equals(page, "Account", StringComparison.OrdinalIgnoreCase))
            return AccountPageView.RootElement;

        if (string.Equals(page, "Download", StringComparison.OrdinalIgnoreCase))
            return DownloadPageView.RootElement;

        if (string.Equals(page, "Install", StringComparison.OrdinalIgnoreCase))
            return InstallPageView.RootElement;

        if (string.Equals(page, "GameSettings", StringComparison.OrdinalIgnoreCase))
            return GameSettingsPageView.RootElement;

        if (string.Equals(page, "Multiplayer", StringComparison.OrdinalIgnoreCase))
            return MultiplayerPageView.RootElement;

        if (string.Equals(page, "Resources", StringComparison.OrdinalIgnoreCase))
            return ResourcesPageView.RootElement;

        if (string.Equals(page, "Settings", StringComparison.OrdinalIgnoreCase))
            return SettingsPageView.RootElement;

        return GeneralPageView.RootElement;
    }

    private void PrewarmTransientUi()
    {
        accountDialogService.Prewarm();

        foreach (var comboBox in FindVisualChildren<AnimatedComboBox>(this))
            comboBox.ApplyTemplate();

        // 折叠的页面不会被测量，虚拟化面板要到第一次真正显示才初始化视口。
        // 实测该初始化占用 UI 线程数十到上百毫秒，整段落在第一次切页的动画里。
        // 这里趁空闲把页面提前实例化一次，让用户点进去时已经是热的。
        PrewarmPageContent(GetPrewarmPages(), 0);
    }

    private FrameworkElement[] GetPrewarmPages() =>
    [
        SettingsPageView,
        DownloadPageView,
        GameSettingsPageView,
        ResourcesPageView,
        AccountPageView,
        MultiplayerPageView,
        InstallPageView
    ];

    /// <summary>
    /// 逐个预热页面内容：临时显示、强制布局，再在更低优先级上收回。
    /// 一次只热一个页面，让两次预热之间能处理输入，避免连成一段长阻塞。
    /// </summary>
    private void PrewarmPageContent(IReadOnlyList<FrameworkElement> pages, int index)
    {
        // 只扫一轮。曾经按"内容异步到达、单轮盖不住"的假设扫过四轮，
        // 但实测第二轮起每轮只有 10ms 且一无所获：需要预热的列表是用户导航时
        // 才触发加载的，不是启动后自动到达，多扫几轮永远扫不到。
        if (index >= pages.Count)
            return;

        var page = pages[index];
        // 已经是当前页说明用户先一步点了过去，本来就热了，跳过。
        if (page.Visibility == Visibility.Visible)
        {
            PrewarmPageContent(pages, index + 1);
            return;
        }

        // 预热本身是一次强制布局，撞进动画就是几十毫秒的掉帧——实测出现过 37.7ms。
        if (UiTransitionGate.IsTransitionActive)
        {
            UiTransitionGate.RunWhenIdle(() => PrewarmPageContent(pages, index));
            return;
        }

        var startedAt = Stopwatch.GetTimestamp();
        var visibilityBinding = PageContentPrewarm.Begin(page);

        // 虚拟化面板把首次视口初始化排在 Background 优先级，所以收尾必须排在更低的
        // ContextIdle 上，等它连同随后的布局一起跑完，页面才算真的热了。
        _ = Dispatcher.BeginInvoke(
            () =>
            {
                // 必须在 End 之前量：End 会把页面恢复成折叠，那时 ActualWidth 归零、
                // 所有 Effect 都算"不可见"，量到的尺寸和可见性全是废数据。
                UiPerformanceLog.LogPageSurface(page, page.Name);
                if (!PageContentPrewarm.End(page, visibilityBinding))
                {
                    logger.LogError(
                        "Failed to restore the page visibility binding after prewarming. Page={PageName}",
                        page.Name);
                }

                logger.LogDebug(
                    "Page content prewarmed. Page={PageName} ElapsedMs={ElapsedMs:F1}",
                    page.Name,
                    Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);
                PrewarmPageContent(pages, index + 1);
            },
            DispatcherPriority.ContextIdle);
    }

    private async void MainWindow_Loaded(object? sender, RoutedEventArgs e)
    {
        // 先显示已 Prime 的界面，再等待完整初始化，避免启动期间窗口长时间空白。
        try
        {
            if (!await viewModel.WaitForUserAgreementDecisionAsync())
                return;

            await viewModel.InitializeCommand.ExecuteAsync(null);
            IsMenuExpanded = viewModel.IsMenuExpanded;
            navigationMenuService.SetExpanded(IsMenuExpanded);
            stateSyncService.Start(() => viewModel.Settings, viewModel.SyncExternalInstanceCatalogAsync);
            _ = Dispatcher.BeginInvoke(PrewarmTransientUi, DispatcherPriority.ContextIdle);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to initialize the main window.");
        }
        finally
        {
            await HideStartupSplashAsync();
        }
    }

    /// <summary>启动初始化完成后淡出加载动画；至少完整播放一遍旋转与呼吸动画（约 2.2 秒）。</summary>
    private async Task HideStartupSplashAsync()
    {
        if (isStartupSplashHidden || StartupSplash is null)
            return;

        isStartupSplashHidden = true;
        try
        {
            // SplashMark 旋转一圈 1.05s、文字呼吸 0.95s，留足两轮让动画完整播放
            var remaining = 2200 - (int)startupSplashWatch.ElapsedMilliseconds;
            if (remaining > 0)
                await Task.Delay(remaining);

            var splash = StartupSplash;
            var fade = new DoubleAnimation
            {
                From = splash.Opacity,
                To = 0,
                Duration = TimeSpan.FromMilliseconds(240),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            splash.BeginAnimation(UIElement.OpacityProperty, fade);
            await Task.Delay(250);
            splash.Visibility = Visibility.Collapsed;
            splash.BeginAnimation(UIElement.OpacityProperty, null);
        }
        catch (Exception exception)
        {
            logger.LogDebug(exception, "Failed to hide the startup splash.");
            try { StartupSplash.Visibility = Visibility.Collapsed; }
            catch (Exception) { /* ignore */ }
        }
    }

    private async void Window_OnClosing(object? sender, CancelEventArgs e)
    {
        // 第一次 Closing 立即隐藏窗口，再在后台完成有界关闭握手；收尾完成后允许真正关闭。
        if (isShutdownComplete)
            return;

        if (!viewModel.CanCloseWindow())
        {
            e.Cancel = true;
            return;
        }

        e.Cancel = true;
        if (isShutdownInProgress)
            return;

        isShutdownInProgress = true;
        var placement = windowPlacementService.Capture(this);
        Hide();
        using var shutdownCancellation = new CancellationTokenSource(ShutdownTimeout);
        try
        {
            await windowPlacementService.SaveAsync(placement, shutdownCancellation.Token);
        }
        catch (OperationCanceledException) when (shutdownCancellation.IsCancellationRequested)
        {
            logger.LogWarning("Timed out saving the main window placement during launcher exit.");
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Failed to save the main window placement during launcher exit.");
        }

        try
        {
            await shutdownService.PrepareForExitAsync(ShutdownTimeout, shutdownCancellation.Token);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Unexpected failure while preparing the launcher to exit.");
        }
        finally
        {
            isShutdownInProgress = false;
            isShutdownComplete = true;
            Close();
        }
    }

    private static IEnumerable<T> FindVisualChildren<T>(DependencyObject root) where T : DependencyObject
    {
        var childCount = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < childCount; index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is T typedChild)
                yield return typedChild;

            foreach (var descendant in FindVisualChildren<T>(child))
                yield return descendant;
        }
    }

    private void Window_OnPreviewDragEnter(object sender, DragEventArgs e)
    {
        CancelPendingDragStateReset();
        HandleDragPreview(e, refreshDialogState: true);
    }

    private void Window_OnPreviewDragOver(object sender, DragEventArgs e)
    {
        CancelPendingDragStateReset();
        HandleDragPreview(e, refreshDialogState: false);
    }

    private void HandleDragPreview(DragEventArgs e, bool refreshDialogState)
    {
        // Preview 路由在页面控件前统一判断当前导航目标，保证全窗口拖放提示一致。
        // 读取拖放数据是跨进程调用，可能以各种方式失败；这里必须兜住：异常一旦从 DragOver
        // 这条高频事件逃逸，全局 DispatcherUnhandledException 只记日志、不标记已处理，进程会直接退出。
        try
        {
            if (HandleThirdPartyAccountDropPreview(e, refreshDialogState))
                return;

            if (HandleDownloadLocalImportPreview(e))
                return;

            if (HandleLocalImportPagePreview(e))
                return;

            HandleFileDropPreview(e);
        }
        catch (Exception exception)
        {
            // 判断不出这次拖放是什么，就退回中立状态并明确拒绝，别让子控件再去踩同一个坑。
            logger.LogWarning(exception, "Failed to evaluate a drag preview over the main window.");
            ResetDragState();
            e.Effects = DragDropEffects.None;
            e.Handled = true;
        }
    }

    private void Window_OnPreviewDragLeave(object sender, DragEventArgs e)
    {
        // WPF 在指针真正离开窗口时走 OleDragLeave，而该回调没有坐标可用，事件里的位置被硬编码成
        // Point(0,0)，任何基于坐标的"是否仍在窗口内"判断都会恒为真，清理因此永远不会执行。
        // 指针在控件之间移动时同样会先收到 DragLeave，但紧跟着就有 DragEnter，
        // 所以这里改为延迟清理：后续拖放事件会撤销它，只有拖放真正结束时才会落地。
        ScheduleDragStateReset();
    }

    private void ScheduleDragStateReset()
    {
        pendingDragStateReset?.Abort();
        pendingDragStateReset = Dispatcher.BeginInvoke(DispatcherPriority.Background, ResetDragState);
    }

    private void CancelPendingDragStateReset()
    {
        pendingDragStateReset?.Abort();
        pendingDragStateReset = null;
    }

    private void ResetDragState()
    {
        pendingDragStateReset = null;
        ClearThirdPartyAccountDropState();
        viewModel.DownloadPage.LocalImportDialog.ClearDropState();
        viewModel.DownloadPage.ClearLocalImportDropState();
        viewModel.GameSettingsPage.ClearImportDropState();
        // 拖放已经结束，无论提示归属于谁都必须收尾。
        floatingMessageService.ClearDragHint();
    }

    private async void Window_OnPreviewDrop(object sender, DragEventArgs e)
    {
        // Drop 后才执行压缩包识别或文件导入，高频 DragOver 阶段只做轻量预览。
        CancelPendingDragStateReset();
        // 松手的瞬间"松开以导入"就已经过时了。提示不再自动消失，若等到下面的
        // 压缩包识别 await 结束才清，整个导入期间它都会挂在屏幕上。
        floatingMessageService.ClearDragHint();
        try
        {
            if (HandleThirdPartyAccountDrop(e))
                return;

            if (HandleDownloadLocalImportDrop(e))
                return;

            if (await HandleLocalImportPageDropAsync(e))
                return;

            var paths = TryGetDroppedPaths(e);
            if (paths is null)
                return;

            e.Handled = true;
            e.Effects = DragDropEffects.None;
            await viewModel.GameSettingsPage.HandleImportDropAsync(paths);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Failed to handle files dropped onto the main window.");
        }
        finally
        {
            // 拖放提示不会自动消失，无论走哪条分支都必须在这里收尾。
            // 若处理过程中已经弹出结果提示，服务会判定当前不是拖放提示而跳过。
            floatingMessageService.ClearDragHint();
        }
    }

    private bool HandleThirdPartyAccountDropPreview(DragEventArgs e, bool refreshDialogState)
    {
        if (refreshDialogState || !ReferenceEquals(cachedThirdPartyAccountDropData, e.Data))
        {
            cachedThirdPartyAccountDropData = e.Data;
            cachedThirdPartyAccountDropResult = AuthlibInjectorServerDropParser.Parse(e.Data);
            cachedThirdPartyAccountDropBlocked =
                cachedThirdPartyAccountDropResult.Status is not AuthlibInjectorServerDropStatus.NotRecognized
                && IsThirdPartyAccountDropBlocked();
        }

        if (cachedThirdPartyAccountDropResult.Status is AuthlibInjectorServerDropStatus.NotRecognized)
        {
            ClearThirdPartyAccountDropHint();
            return false;
        }

        e.Handled = true;
        var canAccept = cachedThirdPartyAccountDropResult.Status is AuthlibInjectorServerDropStatus.Valid
            && !cachedThirdPartyAccountDropBlocked;
        e.Effects = canAccept ? DragDropEffects.Copy : DragDropEffects.None;
        SetThirdPartyAccountDropHint(cachedThirdPartyAccountDropResult.Status is AuthlibInjectorServerDropStatus.Invalid
            ? Strings.Account_ThirdPartyDropInvalidServer
            : cachedThirdPartyAccountDropBlocked
                ? Strings.Account_ThirdPartyDropDialogBusy
                : Strings.Account_ThirdPartyDropReleaseToAdd);
        return true;
    }

    private bool HandleThirdPartyAccountDrop(DragEventArgs e)
    {
        var result = AuthlibInjectorServerDropParser.Parse(e.Data);
        if (result.Status is AuthlibInjectorServerDropStatus.NotRecognized)
        {
            ClearThirdPartyAccountDropState();
            return false;
        }

        e.Handled = true;
        e.Effects = DragDropEffects.None;

        // 地址无效或被弹窗阻塞时，悬停阶段已把 e.Effects 置为 None，此时 DoDragDrop 派发的是
        // DragLeave 而不是 Drop，用户看到的是禁止光标加悬停提示。所以这里只会收到可接受的拖放，
        // 下面的判断纯属防御：一旦真的走到，说明上述前提不成立，日志就是排查线索。
        if (result.Status is not AuthlibInjectorServerDropStatus.Valid
            || IsThirdPartyAccountDropBlocked())
        {
            logger.LogDebug(
                "Discarded an authlib-injector authentication server drop that the preview stage had already rejected. Status={Status}",
                result.Status);
            ClearThirdPartyAccountDropState();
            return true;
        }

        var authenticationServer = result.AuthenticationServer!;
        logger.LogInformation(
            "Accepted an authlib-injector authentication server drop. AuthenticationServerHost={AuthenticationServerHost}",
            new Uri(authenticationServer).Host);
        e.Effects = DragDropEffects.Copy;
        ClearThirdPartyAccountDropState();
        accountDialogService.ShowThirdPartyAddAccountDialog(authenticationServer);
        return true;
    }

    private bool IsThirdPartyAccountDropBlocked()
    {
        if (viewModel.AccountPage.Dialog.IsAddAccountDialogBusy)
            return true;

        // 与具体宿主无关，先求值一次，不必在每个宿主上重复判断对话框步骤。
        var canReuseAddAccountDialog = CanApplyThirdPartyAccountDropToOpenDialog();
        foreach (var host in GetDialogHosts())
        {
            if (!host.IsOpen)
                continue;
            if (!canReuseAddAccountDialog || !ReferenceEquals(host, AddAccountDialogHost))
                return true;
        }

        return false;
    }

    private DialogHost[] GetDialogHosts()
    {
        // 对话框宿主全部是 MainWindow.xaml 里的静态同级元素，可视化树建好后不再增减。
        // 拖动期间每次 DragEnter 都重新遍历整棵（且已预热所有页面的）可视化树代价过高，缓存一次即可。
        if (cachedDialogHosts is { Length: > 0 })
            return cachedDialogHosts;

        cachedDialogHosts = FindVisualChildren<DialogHost>(this).ToArray();
        return cachedDialogHosts;
    }

    private bool CanApplyThirdPartyAccountDropToOpenDialog() =>
        AddAccountDialogHost.IsOpen
        && viewModel.AccountPage.Dialog.IsAddAccountDialogOpen
        && (viewModel.AccountPage.Dialog.IsAccountTypeStep
            || viewModel.AccountPage.Dialog.IsThirdPartyCredentialsStep);

    // 去重与归属都由浮层服务判断，这里只转发意图。
    // 传入 this 是关键：文件拖放同样会流经本处理器，未命中时不能清掉文件导入自己的提示。
    private void SetThirdPartyAccountDropHint(string message) =>
        floatingMessageService.ShowDragHint(this, message);

    private void ClearThirdPartyAccountDropHint() => floatingMessageService.ClearDragHint(this);

    private void ClearThirdPartyAccountDropState()
    {
        cachedThirdPartyAccountDropData = null;
        cachedThirdPartyAccountDropResult = default;
        cachedThirdPartyAccountDropBlocked = false;
        ClearThirdPartyAccountDropHint();
    }

    private void HandleFileDropPreview(DragEventArgs e)
    {
        var paths = TryGetDroppedPaths(e);
        if (paths is null)
        {
            viewModel.GameSettingsPage.ClearImportDropState();
            return;
        }

        var canAccept = viewModel.GameSettingsPage.UpdateImportDropState(paths);
        e.Effects = canAccept ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private bool HandleLocalImportPagePreview(DragEventArgs e)
    {
        if (!IsLocalImportDropPage())
            return false;

        var paths = TryGetDroppedPaths(e);
        var canAccept = false;
        if (paths is null)
            viewModel.DownloadPage.ClearLocalImportDropState();
        else
            canAccept = viewModel.DownloadPage.UpdateLocalImportDropState(paths);

        e.Effects = canAccept ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
        return true;
    }

    private async Task<bool> HandleLocalImportPageDropAsync(DragEventArgs e)
    {
        if (!IsLocalImportDropPage())
            return false;

        var paths = TryGetDroppedPaths(e);
        e.Handled = true;
        e.Effects = DragDropEffects.None;
        try
        {
            if (paths is not null)
                await viewModel.DownloadPage.HandleLocalImportDropAsync(paths);
        }
        finally
        {
            viewModel.DownloadPage.ClearLocalImportDropState();
        }

        return true;
    }

    private bool HandleDownloadLocalImportPreview(DragEventArgs e)
    {
        if (!viewModel.DownloadPage.LocalImportDialog.IsOpen)
            return false;

        var paths = TryGetDroppedPaths(e);
        if (paths is null)
        {
            viewModel.DownloadPage.LocalImportDialog.ClearDropState();
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            return true;
        }

        var canAccept = viewModel.DownloadPage.LocalImportDialog.PreviewDroppedFiles(paths);
        e.Effects = canAccept ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
        return true;
    }

    private bool HandleDownloadLocalImportDrop(DragEventArgs e)
    {
        if (!viewModel.DownloadPage.LocalImportDialog.IsOpen)
            return false;

        var paths = TryGetDroppedPaths(e);
        if (paths is not null)
            viewModel.DownloadPage.LocalImportDialog.ApplyDroppedFiles(paths);
        else
            viewModel.DownloadPage.LocalImportDialog.ClearDropState();

        e.Handled = true;
        e.Effects = DragDropEffects.None;
        return true;
    }

    private static string[]? TryGetDroppedPaths(DragEventArgs e)
    {
        // 只接受系统 FileDrop 格式，并复制为字符串快照，避免异步处理继续持有 DragEventArgs。
        if (!e.Data.GetDataPresent(DataFormats.FileDrop))
            return null;

        return e.Data.GetData(DataFormats.FileDrop) as string[];
    }

    private bool IsLocalImportDropPage()
    {
        return NavigationCatalog.UsesLocalModpackDrop(
            viewModel.CurrentPage,
            viewModel.GameSettingsPage.IsListStep);
    }

    private bool isEasterEggPlaying;
    private bool isEasterEggMorphing;

    /// <summary>"千万别点"彩蛋的另一分支：启动器整体弹性变形、倾斜后回弹。</summary>
    public void PlayEasterEggMorph()
    {
        if (isEasterEggMorphing || isEasterEggPlaying || WindowSurface is null)
            return;

        isEasterEggMorphing = true;
        var originalTransform = WindowSurface.RenderTransform;
        var originalOrigin = WindowSurface.RenderTransformOrigin;
        var scale = new ScaleTransform(1, 1);
        var rotate = new RotateTransform(0);
        var skew = new SkewTransform(0, 0);
        WindowSurface.RenderTransformOrigin = new Point(0.5, 0.5);
        WindowSurface.RenderTransform = new TransformGroup
        {
            Children = { scale, rotate, skew }
        };

        var ease = new CubicEase { EasingMode = EasingMode.EaseInOut };
        AnimateMorphValues(scale, ScaleTransform.ScaleXProperty, [1, 1.14, 0.86, 1.07, 0.98, 1], ease);
        AnimateMorphValues(scale, ScaleTransform.ScaleYProperty, [1, 0.84, 1.15, 0.95, 1.02, 1], ease);
        AnimateMorphValues(rotate, RotateTransform.AngleProperty, [0, 5, -6, 3, -1, 0], ease);
        AnimateMorphValues(skew, SkewTransform.AngleXProperty, [0, -8, 7, -3, 1, 0], ease);

        var restoreTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1900) };
        restoreTimer.Tick += (_, _) =>
        {
            restoreTimer.Stop();
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            rotate.BeginAnimation(RotateTransform.AngleProperty, null);
            skew.BeginAnimation(SkewTransform.AngleXProperty, null);
            WindowSurface.RenderTransform = originalTransform;
            WindowSurface.RenderTransformOrigin = originalOrigin;
            isEasterEggMorphing = false;
        };
        restoreTimer.Start();
    }

    private static void AnimateMorphValues(
        Animatable target,
        DependencyProperty property,
        double[] values,
        IEasingFunction ease)
    {
        var milliseconds = new[] { 0, 220, 520, 860, 1300, 1800 };
        var animation = new DoubleAnimationUsingKeyFrames();
        for (var i = 0; i < values.Length; i++)
            animation.KeyFrames.Add(new EasingDoubleKeyFrame(values[i], KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(milliseconds[i])))
            {
                EasingFunction = ease
            });
        target.BeginAnimation(property, animation);
    }

    /// <summary>"千万别点"彩蛋：PCL2 风格全屏彩带、窗口抖动与弹跳提示。</summary>
    public void PlayEasterEgg()
    {
        if (isEasterEggPlaying || EasterEggOverlay is null || EasterEggConfetti is null)
            return;

        isEasterEggPlaying = true;
        EasterEggOverlay.Visibility = Visibility.Visible;
        EasterEggOverlay.Opacity = 0;
        EasterEggOverlay.BeginAnimation(
            OpacityProperty,
            new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            },
            HandoffBehavior.SnapshotAndReplace);

        EasterEggScale.BeginAnimation(
            ScaleTransform.ScaleXProperty,
            new DoubleAnimation(0.6, 1, TimeSpan.FromMilliseconds(560))
            {
                EasingFunction = new BackEase { Amplitude = 0.35, EasingMode = EasingMode.EaseOut }
            },
            HandoffBehavior.SnapshotAndReplace);
        EasterEggScale.BeginAnimation(
            ScaleTransform.ScaleYProperty,
            new DoubleAnimation(0.6, 1, TimeSpan.FromMilliseconds(560))
            {
                EasingFunction = new BackEase { Amplitude = 0.35, EasingMode = EasingMode.EaseOut }
            },
            HandoffBehavior.SnapshotAndReplace);

        var random = new Random();
        var palette = new[]
        {
            Color.FromRgb(0x21, 0x96, 0xF3), Color.FromRgb(0xF4, 0x3F, 0x5E),
            Color.FromRgb(0xFB, 0xBF, 0x24), Color.FromRgb(0x22, 0xC5, 0x5E),
            Color.FromRgb(0xA8, 0x55, 0xF7), Color.FromRgb(0x06, 0xB6, 0xD4)
        };

        EasterEggConfetti.Children.Clear();
        var width = Math.Max(ActualWidth, 600);
        var height = Math.Max(ActualHeight, 400);
        for (var i = 0; i < 72; i++)
        {
            var color = palette[random.Next(palette.Length)];
            var piece = new Rectangle
            {
                Width = 6 + random.Next(9),
                Height = 6 + random.Next(14),
                RadiusX = 2,
                RadiusY = 2,
                Fill = new SolidColorBrush(color),
                IsHitTestVisible = false
            };
            var startTop = -30 - random.Next(260);
            Canvas.SetLeft(piece, random.Next(0, (int)width));
            Canvas.SetTop(piece, startTop);
            var rotation = new RotateTransform(random.Next(0, 360));
            piece.RenderTransform = rotation;
            EasterEggConfetti.Children.Add(piece);

            var duration = TimeSpan.FromSeconds(1.5 + random.NextDouble() * 1.9);
            piece.BeginAnimation(
                Canvas.TopProperty,
                new DoubleAnimation(startTop, height + 60, duration)
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
                });
            rotation.BeginAnimation(
                RotateTransform.AngleProperty,
                new DoubleAnimation(rotation.Angle, rotation.Angle + 360 + random.Next(360), duration));
        }

        // 窗口轻微抖动（恢复原 RenderTransform，避免影响其他动画）
        var originalTransform = WindowSurface.RenderTransform;
        var shake = new TranslateTransform();
        WindowSurface.RenderTransform = shake;
        var shakeTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(45) };
        var shakeTick = 0;
        shakeTimer.Tick += (_, _) =>
        {
            shakeTick++;
            if (shakeTick > 12)
            {
                shakeTimer.Stop();
                WindowSurface.RenderTransform = originalTransform;
                return;
            }
            var decay = (12 - shakeTick) / 12d;
            shake.X = random.Next(-1, 2) * 9 * decay;
            shake.Y = random.Next(-1, 2) * 6 * decay;
        };
        shakeTimer.Start();

        var hideTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.6) };
        hideTimer.Tick += (_, _) =>
        {
            hideTimer.Stop();
            CloseEasterEgg();
        };
        hideTimer.Start();
    }

    private void CloseEasterEgg()
    {
        if (!isEasterEggPlaying || EasterEggOverlay is null)
            return;

        isEasterEggPlaying = false;
        var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(260))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };
        fade.Completed += (_, _) =>
        {
            EasterEggOverlay.Visibility = Visibility.Collapsed;
            EasterEggConfetti.Children.Clear();
        };
        EasterEggOverlay.BeginAnimation(OpacityProperty, fade, HandoffBehavior.SnapshotAndReplace);
    }

    private void EasterEggOverlay_OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        CloseEasterEgg();
        e.Handled = true;
    }

}
