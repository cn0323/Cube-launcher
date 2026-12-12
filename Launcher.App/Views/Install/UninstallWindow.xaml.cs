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
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Launcher.App.Install;

using System.IO;
using System.Collections.Generic;

namespace Launcher.App.Views.Install;

/// <summary>
/// 卸载程序：确认 → 清理 → 完成。
/// 和安装程序共用样式与动效节奏，避免出现两套观感。
/// </summary>
public partial class UninstallWindow : Window
{
    private static readonly Brush AccentBrush = new SolidColorBrush(Color.FromRgb(0x5D, 0x6C, 0x82));
    private static readonly Brush IdleBrush = new SolidColorBrush(Color.FromRgb(0xDD, 0xE3, 0xEB));
    private static readonly Brush DoneBrush = new SolidColorBrush(Color.FromRgb(0x1F, 0xBF, 0x74));
    private static readonly Brush ActiveLabelBrush = new SolidColorBrush(Color.FromRgb(0x2A, 0x32, 0x3E));

    private readonly LauncherInstallService service = new();
    private readonly string installDirectory;
    private int step;
    private bool busy;
    private bool uninstalled;
    private bool needsSelfDelete;
    private double lastFraction;

    public UninstallWindow(string? installDirectory = null)
    {
        InitializeComponent();

        this.installDirectory = ResolveDirectory(installDirectory);
        LocationText.Text = this.installDirectory;
        SizeText.Text = $"{LauncherInstallLayout.FormatSize(LauncherInstallLayout.GetDirectorySize(this.installDirectory))} · 程序本体";

        var minecraftDirectory = ResolveMinecraftDirectory();
        var minecraftSize = LauncherInstallLayout.GetDirectorySize(minecraftDirectory);

        if (minecraftSize <= 0)
        {
            // 没装过游戏或者装在别处，这一项就没什么可删的，直接不给勾。
            RemoveMinecraftCheck.IsEnabled = false;
            RemoveMinecraftCheck.IsChecked = false;
            MinecraftHintText.Text = "这个目录里没有 .minecraft，跳过。";
        }
        else
        {
            MinecraftHintText.Text =
                $"实例、存档、资源包和 Mod，实际占用 {LauncherInstallLayout.FormatSize(minecraftSize)}。删除后无法恢复，也不会进回收站。";
        }

        ProgressTrack.SizeChanged += (_, _) => AnimateProgress(lastFraction);

        ShowStep(0, 1);
        Loaded += OnLoaded;
    }

    /// <summary>卸载会删掉当前进程时，关闭窗口后由调用方负责收尾。</summary>
    public bool NeedsSelfDelete => needsSelfDelete;

    public string InstallDirectory => installDirectory;

    private static string ResolveDirectory(string? candidate)
    {
        if (!string.IsNullOrWhiteSpace(candidate))
            return candidate;

        var installed = LauncherInstallLayout.InstalledDirectory;
        if (!string.IsNullOrWhiteSpace(installed))
            return installed;

        return LauncherInstallLayout.CurrentDirectory;
    }

    protected override void OnClosed(EventArgs e)
    {
        // 进程自己就在被删的目录里时，退出后由脚本补最后一刀。
        if (needsSelfDelete)
            LauncherInstallService.ScheduleSelfDelete(installDirectory);

        base.OnClosed(e);
    }
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        RootCard.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(240))
        {
            EasingFunction = ease,
        });
        RootScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.975, 1, TimeSpan.FromMilliseconds(320))
        {
            EasingFunction = new QuarticEase { EasingMode = EasingMode.EaseOut },
        });
        RootScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.975, 1, TimeSpan.FromMilliseconds(320))
        {
            EasingFunction = new QuarticEase { EasingMode = EasingMode.EaseOut },
        });
        RootOffset.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(16, 0, TimeSpan.FromMilliseconds(340))
        {
            EasingFunction = new QuarticEase { EasingMode = EasingMode.EaseOut },
        });
    }

    private void ShowStep(int index, int direction)
    {
        var panels = new FrameworkElement[] { StepConfirm, StepProgress, StepDone };
        step = index;

        for (var i = 0; i < panels.Length; i++)
        {
            if (i == index || panels[i].Visibility != Visibility.Visible)
                continue;

            FadeOut(panels[i]);
        }

        var target = panels[index];
        target.Visibility = Visibility.Visible;
        target.Opacity = 0;

        if (target.RenderTransform is not TranslateTransform translate)
        {
            translate = new TranslateTransform();
            target.RenderTransform = translate;
        }

        translate.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(
            direction >= 0 ? 26 : -26,
            0,
            TimeSpan.FromMilliseconds(320))
        {
            EasingFunction = new QuarticEase { EasingMode = EasingMode.EaseOut },
        });

        target.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        });

        UpdateDots(index);

        HeaderHint.Text = index switch
        {
            0 => "第 1 步 · 确认",
            1 => "第 2 步 · 正在清理",
            _ => "第 3 步 · 完成",
        };

        switch (index)
        {
            case 0:
                PrimaryButton.Content = "卸载";
                PrimaryButton.Visibility = Visibility.Visible;
                CancelButton.Visibility = Visibility.Visible;
                StepIndicator.Visibility = Visibility.Visible;
                break;
            case 1:
                PrimaryButton.Visibility = Visibility.Collapsed;
                CancelButton.Visibility = Visibility.Collapsed;
                StepIndicator.Visibility = Visibility.Visible;
                break;
            default:
                PrimaryButton.Content = "关闭";
                PrimaryButton.Visibility = Visibility.Visible;
                CancelButton.Visibility = Visibility.Collapsed;
                StepIndicator.Visibility = Visibility.Collapsed;
                break;
        }
    }

    private static void FadeOut(FrameworkElement element)
    {
        var fade = new DoubleAnimation(element.Opacity, 0, TimeSpan.FromMilliseconds(110))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn },
        };
        fade.Completed += (_, _) =>
        {
            element.Visibility = Visibility.Collapsed;
            element.BeginAnimation(OpacityProperty, null);
            element.Opacity = 1;
        };
        element.BeginAnimation(OpacityProperty, fade);
    }

    private void UpdateDots(int index)
    {
        var dots = new[] { Dot0, Dot1, Dot2 };
        for (var i = 0; i < dots.Length; i++)
        {
            dots[i].Background = i <= index ? AccentBrush : IdleBrush;
            dots[i].BeginAnimation(WidthProperty, new DoubleAnimation(i == index ? 22 : 6, TimeSpan.FromMilliseconds(280))
            {
                EasingFunction = new QuarticEase { EasingMode = EasingMode.EaseOut },
            });
        }
    }

    private async void PrimaryButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (busy)
            return;

        if (uninstalled)
        {
            Close();
            return;
        }

        await RunUninstallAsync();
    }

    private async Task RunUninstallAsync()
    {
        busy = true;
        PrimaryButton.IsEnabled = false;
        CloseButton.IsEnabled = false;
        ErrorText.Visibility = Visibility.Collapsed;
        ResetSteps();
        ShowStep(1, 1);

        var request = new LauncherUninstallRequest(
            installDirectory,
            RemoveDataCheck.IsChecked == true,
            RemoveMinecraftCheck.IsChecked == true);
        var progress = new Progress<LauncherInstallProgress>(ApplyProgress);

        try
        {
            needsSelfDelete = await service.UninstallAsync(request, progress);
            uninstalled = true;

            // 让进度条和最后一项对勾走完再切页，避免一闪而过。
            await Task.Delay(520);

            DoneSummary.Text = "程序和快捷方式都删掉了。";
            UpdateDoneLeftovers();

            ShowStep(2, 1);
            PlayDoneAnimation();
            busy = false;
            PrimaryButton.IsEnabled = true;
            CloseButton.IsEnabled = true;
        }
        catch (Exception ex)
        {
            busy = false;
            PrimaryButton.IsEnabled = true;
            CloseButton.IsEnabled = true;
            ShowStep(0, -1);
            ShowError($"没卸载干净：{ex.Message}");
        }
    }

    /// <summary>.minecraft 跟着 exe 走；如果运行目录和安装目录不同，优先取有内容的那一个。</summary>
    private string ResolveMinecraftDirectory()
    {
        var candidates = new[]
        {
            LauncherInstallLayout.ResolveMinecraftDirectory(installDirectory),
            LauncherInstallLayout.ResolveMinecraftDirectory(LauncherInstallLayout.CurrentDirectory),
        };

        foreach (var candidate in candidates)
        {
            if (Directory.Exists(candidate))
                return candidate;
        }

        return candidates[0];
    }

    /// <summary>完成页按用户实际勾选的情况，说清楚还剩什么。</summary>
    private void UpdateDoneLeftovers()
    {
        var kept = new List<string>();

        if (RemoveDataCheck.IsChecked != true)
            kept.Add("CL 文件夹（设置、缓存、日志和登录令牌）");

        if (RemoveMinecraftCheck.IsChecked == true)
        {
            // 全删干净，收尾提示就没必要再摆一个空卡片。
            DoneLeftoverPanel.Visibility = Visibility.Collapsed;
        }
        else
        {
            kept.Add(".minecraft 文件夹（实例、存档、资源包和 Mod）");
        }

        if (kept.Count == 0)
        {
            DoneLeftoverPanel.Visibility = Visibility.Collapsed;
            return;
        }

        DoneLeftoverPanel.Visibility = Visibility.Visible;
        DoneLeftoverTitle.Text = "还留着的东西";
        DoneLeftoverText.Text = string.Join("\n", kept) + "\n想彻底清干净，删掉对应文件夹即可。";
    }

    private void ApplyProgress(LauncherInstallProgress value)
    {
        StageText.Text = value.Stage;
        PercentText.Text = $"{(int)Math.Round(value.Fraction * 100)}%";
        StageIndexText.Text = $"{Math.Min(value.StepIndex + 1, 4)} / 4";
        lastFraction = value.Fraction;
        AnimateProgress(value.Fraction);
        MarkStep(value.StepIndex);
    }

    private void AnimateProgress(double fraction)
    {
        var width = Math.Max(0, ProgressTrack.ActualWidth * Math.Clamp(fraction, 0, 1));
        ProgressFill.BeginAnimation(WidthProperty, new DoubleAnimation(width, TimeSpan.FromMilliseconds(360))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        });
    }

    private void ResetSteps()
    {
        var marks = new[] { StepMark0, StepMark1, StepMark2, StepMark3 };
        var ticks = new[] { StepTick0, StepTick1, StepTick2, StepTick3 };
        var labels = new[] { StepLabel0, StepLabel1, StepLabel2, StepLabel3 };

        for (var i = 0; i < marks.Length; i++)
        {
            marks[i].Stroke = new SolidColorBrush(Color.FromRgb(0xC9, 0xD3, 0xE0));
            marks[i].Fill = Brushes.Transparent;
            ticks[i].Opacity = 0;
            labels[i].Foreground = new SolidColorBrush(Color.FromRgb(0x8A, 0x93, 0xA0));
        }
    }

    private void MarkStep(int index)
    {
        var marks = new[] { StepMark0, StepMark1, StepMark2, StepMark3 };
        var labels = new[] { StepLabel0, StepLabel1, StepLabel2, StepLabel3 };

        for (var i = 0; i < marks.Length; i++)
        {
            if (i == index)
            {
                marks[i].Stroke = AccentBrush;
                labels[i].Foreground = ActiveLabelBrush;
            }

            if (i < index)
                CompleteStep(i);
        }

        if (index >= marks.Length - 1)
            CompleteStep(marks.Length - 1);
    }

    private void CompleteStep(int index)
    {
        var marks = new[] { StepMark0, StepMark1, StepMark2, StepMark3 };
        var ticks = new[] { StepTick0, StepTick1, StepTick2, StepTick3 };
        var labels = new[] { StepLabel0, StepLabel1, StepLabel2, StepLabel3 };

        marks[index].Stroke = DoneBrush;
        marks[index].Fill = DoneBrush;
        labels[index].Foreground = ActiveLabelBrush;

        var tick = ticks[index];
        if (tick.Opacity >= 1)
            return;

        tick.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        });
    }

    private void PlayDoneAnimation()
    {
        DoneHalo.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(240)));
        DoneHaloScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.7, 1, TimeSpan.FromMilliseconds(420))
        {
            EasingFunction = new BackEase { Amplitude = 0.3, EasingMode = EasingMode.EaseOut },
        });
        DoneHaloScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.7, 1, TimeSpan.FromMilliseconds(420))
        {
            EasingFunction = new BackEase { Amplitude = 0.3, EasingMode = EasingMode.EaseOut },
        });
        DoneTick.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220))
        {
            BeginTime = TimeSpan.FromMilliseconds(90),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        });
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
        ErrorText.Opacity = 0;
        ErrorText.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200)));
    }

    private void CloseButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (busy)
            return;

        Close();
    }

    private void Window_OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject source && FindAncestor<Button>(source) is not null)
            return;

        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            // 同上。
        }
    }

    private static T? FindAncestor<T>(DependencyObject node)
        where T : DependencyObject
    {
        var current = node;
        while (current is not null)
        {
            if (current is T match)
                return match;

            current = VisualTreeHelper.GetParent(current);
        }

        return null;
    }
}
