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

using System.Windows;
using System.Windows.Controls;
using Launcher.App.Behaviors;
using Launcher.App.Install;

namespace Launcher.App.Views.Settings;

public partial class InfoSettingsView : UserControl
{
    private int entranceToken;

    public InfoSettingsView()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            // 每次切到"关于 / 引用的项目"时播放 PCL2 逐项进场动画。
            VirtualizedListItemStateBehavior.SetEntranceAnimationToken(
                ReferenceProjectList,
                ++entranceToken);
        };
    }

    private void InstallButton_OnClick(object sender, RoutedEventArgs e)
    {
        var window = new Views.Install.SetupWindow
        {
            Owner = Window.GetWindow(this),
        };
        window.ShowDialog();

        (DataContext as ViewModels.Settings.InfoSettingsViewModel)?.RefreshInstallState();
    }

    private void UninstallButton_OnClick(object sender, RoutedEventArgs e)
    {
        var directory = LauncherInstallLayout.InstalledDirectory;
        if (string.IsNullOrWhiteSpace(directory))
            return;

        var window = new Views.Install.UninstallWindow(directory)
        {
            Owner = Window.GetWindow(this),
        };
        window.ShowDialog();

        // 程序正跑在安装目录里，卸载完成后要退出，延迟脚本才能清掉剩下的文件。
        if (window.NeedsSelfDelete)
            System.Windows.Application.Current?.Shutdown();
    }

    private void OnboardingButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is not ViewModels.Settings.InfoSettingsViewModel viewModel)
            return;

        var window = new Views.Onboarding.OnboardingWindow(
            viewModel.CurrentThemeId,
            viewModel.CurrentFollowSystemTheme,
            viewModel.CurrentLanguageId)
        {
            Owner = Window.GetWindow(this),
        };
        window.ShowDialog();

        if (window.Completed)
            viewModel.ApplyOnboardingChoices(window.SelectedTheme, window.FollowSystem, window.SelectedLanguage);
    }

    private void CheckUpdatesButton_OnRequestBringIntoView(object sender, RequestBringIntoViewEventArgs e)
    {
        e.Handled = true;
    }
}
