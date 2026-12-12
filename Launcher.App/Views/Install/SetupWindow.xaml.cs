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

using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Launcher.App.Install;
using Microsoft.Win32;

using System.IO;

namespace Launcher.App.Views.Install;

/// <summary>
/// 安装程序：选位置 → 复制文件 → 完成。
/// 三步之间用位移加淡入切换，进度条宽度做缓动，避免跳帧。
/// </summary>
public partial class SetupWindow : Window
{
    private static readonly Brush AccentBrush = new SolidColorBrush(Color.FromRgb(0x0A, 0x84, 0xF5));
    private static readonly Brush IdleBrush = new SolidColorBrush(Color.FromRgb(0xDD, 0xE3, 0xEB));
    private static readonly Brush DoneBrush = new SolidColorBrush(Color.FromRgb(0x1F, 0xBF, 0x74));
    private static readonly Brush ActiveLabelBrush = new SolidColorBrush(Color.FromRgb(0x2A, 0x32, 0x3E));

    private readonly LauncherInstallService service = new();
    private int step;
    private bool busy;
    private bool installed;
    private bool launchedInstalledCopy;
    private double lastFraction;

    /// <summary>完成页勾了「启动」并且已经拉起安装目录里的副本。</summary>
    public bool LaunchedInstalledCopy => launchedInstalledCopy;

    public SetupWindow()
    {
        InitializeComponent();

        InstallPathBox.Text = LauncherInstallLayout.DefaultInstallDirectory;
        SizeHint.Text = $"程序本体约 {LauncherInstallLayout.FormatSize(EstimatePayloadSize())}，装好后另占少量配置与缓存空间。";

        // 首次展示进度页时轨道还没量出宽度，布局完成后按当前比例补一次。
        ProgressTrack.SizeChanged += (_, _) => AnimateProgress(lastFraction);

        ShowStep(0, 1);
        Loaded += OnLoaded;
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
        var panels = new FrameworkElement[] { StepOptions, StepProgress, StepDone };
        step = index;

        for (var i = 0; i < panels.Length; i++)
        {
            if (i == index)
                continue;

            if (panels[i].Visibility == Visibility.Visible)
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
        UpdateFooter(index);

        HeaderHint.Text = index switch
        {
            0 => "第 1 步 · 选择位置",
            1 => "第 2 步 · 正在写入",
            _ => "第 3 步 · 完成",
        };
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
            var width = i == index ? 22d : 6d;
            dots[i].Background = i <= index ? AccentBrush : IdleBrush;
            dots[i].BeginAnimation(WidthProperty, new DoubleAnimation(width, TimeSpan.FromMilliseconds(280))
            {
                EasingFunction = new QuarticEase { EasingMode = EasingMode.EaseOut },
            });
        }
    }

    private void UpdateFooter(int index)
    {
        switch (index)
        {
            case 0:
                PrimaryButton.Content = "安装";
                PrimaryButton.Visibility = Visibility.Visible;
                CancelButton.Visibility = Visibility.Visible;
                CancelButton.Content = "取消";
                StepIndicator.Visibility = Visibility.Visible;
                break;
            case 1:
                PrimaryButton.Visibility = Visibility.Collapsed;
                CancelButton.Visibility = Visibility.Collapsed;
                StepIndicator.Visibility = Visibility.Visible;
                break;
            default:
                PrimaryButton.Content = LaunchAfterInstallCheck.IsChecked == true ? "启动并完成" : "完成";
                PrimaryButton.Visibility = Visibility.Visible;
                CancelButton.Visibility = Visibility.Collapsed;
                StepIndicator.Visibility = Visibility.Collapsed;
                break;
        }
    }

    private async void PrimaryButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (busy)
            return;

        if (installed)
        {
            if (LaunchAfterInstallCheck.IsChecked == true)
            {
                LaunchInstalledCopy();
                launchedInstalledCopy = true;
            }

            Close();
            return;
        }

        await RunInstallAsync();
    }

    private async Task RunInstallAsync()
    {
        var path = InstallPathBox.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(path))
        {
            ShowError("请先选一个安装位置。");
            return;
        }

        if (path.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
        {
            ShowError("这个路径里有不能用作文件夹名的字符。");
            return;
        }

        if (string.Equals(Path.GetPathRoot(Path.GetFullPath(path))?.TrimEnd('\\'), Path.GetFullPath(path).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
        {
            ShowError("安装位置不能是磁盘根目录，换一个文件夹吧。");
            return;
        }

        ErrorText.Visibility = Visibility.Collapsed;
        busy = true;
        PrimaryButton.IsEnabled = false;
        CloseButton.IsEnabled = false;
        ResetSteps();

        var request = new LauncherInstallRequest(
            path,
            DesktopShortcutCheck.IsChecked == true,
            StartMenuShortcutCheck.IsChecked == true,
            LaunchAfterInstallCheck.IsChecked == true);

        ShowStep(1, 1);

        var progress = new Progress<LauncherInstallProgress>(ApplyProgress);
        try
        {
            await service.InstallAsync(request, progress);
            installed = true;

            DoneSummary.Text = $"已经装到 {Path.GetFullPath(path)}。桌面和开始菜单里的快捷方式可以直接打开。";
            ShowDataHint(Path.GetFullPath(path));
            ShowStep(2, 1);
            PlayDoneAnimation();
        }
        catch (Exception ex)
        {
            busy = false;
            PrimaryButton.IsEnabled = true;
            CloseButton.IsEnabled = true;
            ShowStep(0, -1);
            ShowError($"安装没完成：{ex.Message}");
        }
    }

    /// <summary>
    /// .minecraft 与 CL 不跟着安装走。原来的目录里还有数据时说明一句，
    /// 免得用户装完打开发现实例是空的。
    /// </summary>
    private void ShowDataHint(string targetDirectory)
    {
        var source = LauncherInstallLayout.CurrentDirectory;
        if (string.Equals(source.TrimEnd('\\'), targetDirectory.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
            return;

        var sourceMinecraft = LauncherInstallLayout.ResolveMinecraftDirectory(source);
        var targetMinecraft = LauncherInstallLayout.ResolveMinecraftDirectory(targetDirectory);

        if (!Directory.Exists(sourceMinecraft) || Directory.Exists(targetMinecraft))
            return;

        DoneDataHint.Text = $"原来的游戏目录还在 {sourceMinecraft}，没有搬过来。打开启动器后在 设置 → 游戏目录 里指过去就行。";
        DoneDataHint.Visibility = Visibility.Visible;
    }

    private void ApplyProgress(LauncherInstallProgress value)
    {
        StageText.Text = value.Stage;
        PercentText.Text = $"{(int)Math.Round(value.Fraction * 100)}%";
        // 收尾那一步的 StepIndex 会等于 4，显示成「5 / 4」就别扭了。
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
        var ticks = new[] { StepTick0, StepTick1, StepTick2, StepTick3 };
        var labels = new[] { StepLabel0, StepLabel1, StepLabel2, StepLabel3 };

        for (var i = 0; i < marks.Length; i++)
        {
            // 当前步骤在跑的时候先点亮，跑完换对勾。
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

        busy = false;
        PrimaryButton.IsEnabled = true;
        CloseButton.IsEnabled = true;
    }

    private void BrowseButton_OnClick(object sender, RoutedEventArgs e)
    {
        try
        {
            var dialog = new OpenFolderDialog
            {
                Title = "选择安装位置",
                InitialDirectory = Directory.Exists(InstallPathBox.Text) ? InstallPathBox.Text : LauncherInstallLayout.DefaultInstallDirectory,
                Multiselect = false,
            };

            if (dialog.ShowDialog(this) == true && !string.IsNullOrWhiteSpace(dialog.FolderName))
                InstallPathBox.Text = Path.Combine(dialog.FolderName, "CubeLauncher");
        }
        catch
        {
            // 系统对话框不可用时保留手填路径，不影响安装。
        }
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
        ErrorText.Opacity = 0;
        ErrorText.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200)));
    }

    private void LaunchInstalledCopy()
    {
        try
        {
            var directory = InstallPathBox.Text?.Trim() ?? LauncherInstallLayout.DefaultInstallDirectory;
            var executable = Path.Combine(directory, Path.GetFileName(LauncherInstallLayout.CurrentExecutablePath));
            if (!File.Exists(executable))
                return;

            Process.Start(new ProcessStartInfo
            {
                FileName = executable,
                WorkingDirectory = directory,
                UseShellExecute = true,
            });
        }
        catch
        {
            // 启动失败也把安装程序关掉，用户可以从快捷方式再打开。
        }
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
            // 按下点落在非拖动区时忽略。
        }
    }

    private static long EstimatePayloadSize()
    {
        try
        {
            long total = 0;
            foreach (var file in Directory.EnumerateFiles(LauncherInstallLayout.CurrentDirectory, "*", SearchOption.AllDirectories))
            {
                var extension = Path.GetExtension(file);
                if (!extension.Equals(".exe", StringComparison.OrdinalIgnoreCase)
                    && !extension.Equals(".dll", StringComparison.OrdinalIgnoreCase)
                    && !extension.Equals(".json", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                total += new FileInfo(file).Length;
            }

            return total;
        }
        catch
        {
            return 0;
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
