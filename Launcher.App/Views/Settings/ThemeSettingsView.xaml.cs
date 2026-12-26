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

using System;
using System.Windows;
using System.Windows.Controls;
using Launcher.App.ViewModels.Settings;
using Launcher.App.Views.Shell;

namespace Launcher.App.Views.Settings;

public partial class ThemeSettingsView : UserControl
{
    private static readonly Random EasterEggRandom = new();

    public ThemeSettingsView()
    {
        InitializeComponent();
    }

    private void NeverClickButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is not MainWindow window)
            return;

        // 4 选 1：0/1/2 随机播放三个视频中的一个，3 让启动器整体变形。
        var roll = EasterEggRandom.Next(4);
        if (roll == 3)
        {
            window.PlayEasterEggMorph();
            return;
        }

        window.PlayEasterEgg();
        (DataContext as ThemeSettingsViewModel)?.OpenEasterEggVideo(roll);
    }
}
