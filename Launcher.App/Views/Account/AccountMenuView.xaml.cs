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
using System.Windows.Threading;
using Launcher.App.ViewModels.Account;

namespace Launcher.App.Views.Account;

public partial class AccountMenuView : UserControl
{
    public AccountMenuView()
    {
        InitializeComponent();
    }

    private void AccountTabButton_OnClick(object sender, RoutedEventArgs e)
    {
        // 与旧侧栏按钮一致：再次点击当前选中的账户标签时刷新右侧内容。
        if (sender is not FrameworkElement { DataContext: AccountItemViewModel { IsSelected: true } })
            return;

        Dispatcher.BeginInvoke(RefreshSelectedAccountContentAsync, DispatcherPriority.Background);
    }

    private async void RefreshSelectedAccountContentAsync()
    {
        if (DataContext is AccountPageViewModel viewModel)
            await viewModel.Appearance.RefreshCurrentSecondaryContentAsync();
    }
}
