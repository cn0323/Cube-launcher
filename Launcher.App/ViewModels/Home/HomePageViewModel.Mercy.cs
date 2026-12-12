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
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Launcher.App.Resources;
using Launcher.Domain.Models;

namespace Launcher.App.ViewModels.Home;

/// <summary>
/// 首页右下角那只小木鱼：敲一下加一次，跨过台阶就放一次特效。
/// 计数写进设置，重开启动器接着累计。
/// </summary>
public sealed partial class HomePageViewModel
{
    /// <summary>里程碑台阶，到了就放特效。</summary>
    private static readonly int[] MercyMilestones = [10, 30, 50, 100, 200, 500, 1000, 2000, 5000, 10000];

    /// <summary>最后一档之后按这个步长继续往上涨，不会卡住。</summary>
    private const int MercyEndlessStep = 10000;

    [ObservableProperty]
    private int mercyBellCount;

    /// <summary>敲了多少下，带千位分隔。</summary>
    public string MercyCountText => MercyBellCount.ToString("N0", CultureInfo.CurrentCulture);

    /// <summary>下一个要够到的数字。</summary>
    public int MercyNextTarget => ResolveMercyRange(MercyBellCount).Next;

    /// <summary>「下一目标 1,000」。</summary>
    public string MercyTargetText => string.Format(
        CultureInfo.CurrentCulture,
        Strings.Home_MercyBellNextTarget,
        MercyNextTarget.ToString("N0", CultureInfo.CurrentCulture));

    /// <summary>这一档已经走了多少，0~1，给细进度条用。</summary>
    public double MercyProgress
    {
        get
        {
            var (previous, next) = ResolveMercyRange(MercyBellCount);
            var span = next - previous;
            if (span <= 0)
                return 1;

            return Math.Clamp((MercyBellCount - previous) / (double)span, 0, 1);
        }
    }

    /// <summary>敲到里程碑时触发，视图据此放金光和飘字。</summary>
    public event EventHandler<MercyBellHitEventArgs>? MercyBellHit;

    [RelayCommand]
    private void HitMercyBell()
    {
        MercyBellCount++;

        settings.MercyBellCount = MercyBellCount;
        settingsPersistence?.Update(current => current.MercyBellCount = MercyBellCount);

        OnPropertyChanged(nameof(MercyCountText));
        OnPropertyChanged(nameof(MercyTargetText));
        OnPropertyChanged(nameof(MercyNextTarget));
        OnPropertyChanged(nameof(MercyProgress));

        MercyBellHit?.Invoke(
            this,
            new MercyBellHitEventArgs(MercyBellCount, IsMercyMilestone(MercyBellCount)));
    }

    private void InitializeMercyBell(LauncherSettings launcherSettings)
    {
        MercyBellCount = Math.Max(0, launcherSettings.MercyBellCount);
    }

    private static bool IsMercyMilestone(int count) =>
        Array.IndexOf(MercyMilestones, count) >= 0 ||
        (count > MercyMilestones[^1] && count % MercyEndlessStep == 0);

    /// <summary>当前所在区间：上一个已达成的台阶、下一个目标。</summary>
    private static (int Previous, int Next) ResolveMercyRange(int count)
    {
        if (count < 0)
            count = 0;

        var previous = 0;
        foreach (var milestone in MercyMilestones)
        {
            if (count < milestone)
                return (previous, milestone);

            previous = milestone;
        }

        var next = (count / MercyEndlessStep + 1) * MercyEndlessStep;
        return (next - MercyEndlessStep, next);
    }
}

/// <summary>敲了一下木鱼：总数，以及是不是刚好跨过台阶。</summary>
public sealed record MercyBellHitEventArgs(int Count, bool ReachedMilestone);
