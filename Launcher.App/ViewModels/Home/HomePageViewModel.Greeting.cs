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

using System.Globalization;
using System.Windows.Threading;
using Launcher.App.Resources;

namespace Launcher.App.ViewModels.Home;

/// <summary>首页右上角的问候语与时钟。</summary>
public sealed partial class HomePageViewModel
{
    private DispatcherTimer? homeClock;
    private string clockTimeText = string.Empty;
    private string clockDateText = string.Empty;

    /// <summary>「你好，ChongNian1」；没登录的时候只说「你好」。</summary>
    public string GreetingText => HasSelectedAccount
        ? string.Format(CultureInfo.CurrentCulture, Strings.Home_GreetingFormat, HomeAccountDisplayName)
        : Strings.Home_GreetingGuest;

    /// <summary>当前时间，24 小时制并带秒，每秒跟着走。</summary>
    public string ClockTimeText
    {
        get => clockTimeText;
        private set => SetProperty(ref clockTimeText, value);
    }

    /// <summary>日期 + 星期，跟着当前语言走。</summary>
    public string ClockDateText
    {
        get => clockDateText;
        private set => SetProperty(ref clockDateText, value);
    }

    /// <summary>首页第一次显示时调一次即可，重复调用不会叠加计时器。</summary>
    public void StartClock()
    {
        RefreshClock();

        if (homeClock is not null)
            return;

        homeClock = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(1)
        };

        homeClock.Tick += (_, _) => RefreshClock();
        homeClock.Start();
    }

    private void RefreshClock()
    {
        var now = DateTime.Now;
        var culture = CultureInfo.CurrentCulture;

        ClockTimeText = now.ToString("HH:mm:ss", culture);
        ClockDateText = $"{now.ToString("d", culture)} · {culture.DateTimeFormat.GetDayName(now.DayOfWeek)}";
    }
}
