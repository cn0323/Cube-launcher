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

using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Launcher.App.Resources;
using Launcher.App.ViewModels.Download;

namespace Launcher.App.Views.Shell;

/// <summary>
/// 侧栏顶部的下载悬浮舱：任何下载开始时从胶囊上方弹出一颗黑色小岛，
/// 先露一个图标，再横向展开显示标题、百分比与速度，结束后自己收回去。
/// </summary>
public partial class DownloadIslandView : UserControl
{
    /// <summary>收起态宽度，和侧栏胶囊同宽。</summary>
    private const double CollapsedWidth = 76;

    /// <summary>展开态宽度。</summary>
    private const double ExpandedWidth = 236;

    /// <summary>圆环周长换算成线宽单位：中线直径 18px × π ÷ 2px 线宽 ≈ 28.27。</summary>
    private const double RingCircumferenceUnits = 28.27;

    private static readonly Brush RunningBrush = CreateBrush("#6CC0FF");
    private static readonly Brush SuccessBrush = CreateBrush("#4ADE80");
    private static readonly Brush FailedBrush = CreateBrush("#F87171");

    private DownloadTasksPageViewModel? attached;
    private bool isOpen;
    private bool wasRunning;
    private string? finishedTitle;
    private bool finishedSuccessfully;

    public DownloadIslandView()
    {
        InitializeComponent();

        Loaded += (_, _) => Attach(Source);
        Unloaded += (_, _) => Detach();
    }

    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source),
        typeof(DownloadTasksPageViewModel),
        typeof(DownloadIslandView),
        new PropertyMetadata(null, OnSourcePropertyChanged));

    public static readonly DependencyProperty NavigateCommandProperty = DependencyProperty.Register(
        nameof(NavigateCommand),
        typeof(ICommand),
        typeof(DownloadIslandView),
        new PropertyMetadata(null));

    public static readonly DependencyProperty NavigateParameterProperty = DependencyProperty.Register(
        nameof(NavigateParameter),
        typeof(object),
        typeof(DownloadIslandView),
        new PropertyMetadata(null));

    /// <summary>下载任务集合，通常是 MainViewModel.DownloadTasksPage。</summary>
    public DownloadTasksPageViewModel? Source
    {
        get => (DownloadTasksPageViewModel?)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public ICommand? NavigateCommand
    {
        get => (ICommand?)GetValue(NavigateCommandProperty);
        set => SetValue(NavigateCommandProperty, value);
    }

    public object? NavigateParameter
    {
        get => GetValue(NavigateParameterProperty);
        set => SetValue(NavigateParameterProperty, value);
    }

    private static void OnSourcePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DownloadIslandView view && view.IsLoaded)
            view.Attach(e.NewValue as DownloadTasksPageViewModel);
    }

    private void Attach(DownloadTasksPageViewModel? source)
    {
        if (ReferenceEquals(attached, source))
            return;

        Detach();
        attached = source;

        if (attached is null)
            return;

        attached.Tasks.CollectionChanged += Tasks_OnCollectionChanged;
        foreach (var task in attached.Tasks)
            task.PropertyChanged += Task_OnPropertyChanged;

        Refresh();
    }

    private void Detach()
    {
        if (attached is null)
            return;

        attached.Tasks.CollectionChanged -= Tasks_OnCollectionChanged;
        foreach (var task in attached.Tasks)
            task.PropertyChanged -= Task_OnPropertyChanged;

        attached = null;
    }

    private void Tasks_OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems is not null)
        {
            foreach (DownloadTaskItem task in e.NewItems)
                task.PropertyChanged += Task_OnPropertyChanged;
        }

        if (e.OldItems is not null)
        {
            foreach (DownloadTaskItem task in e.OldItems)
                task.PropertyChanged -= Task_OnPropertyChanged;
        }

        Refresh();
    }

    private void Task_OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is DownloadTaskItem task && e.PropertyName is nameof(DownloadTaskItem.State))
        {
            if (task.State is DownloadTaskState.Completed)
            {
                finishedTitle = task.Title;
                finishedSuccessfully = true;
            }
            else if (task.State is DownloadTaskState.Failed)
            {
                finishedTitle = task.Title;
                finishedSuccessfully = false;
            }
        }

        Refresh();
    }

    private void Refresh()
    {
        if (attached is null)
            return;

        // 进度报告可能来自后台线程，碰 UI 前先回到 Dispatcher。
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(Refresh, DispatcherPriority.Normal);
            return;
        }

        var running = attached.Tasks
            .Where(task => task.State is DownloadTaskState.Running)
            .ToList();

        if (running.Count > 0)
        {
            wasRunning = true;
            ApplyRunning(running);
            Open();
            return;
        }

        if (!wasRunning)
            return;

        wasRunning = false;
        ApplyFinished();
        Close();
    }

    private void ApplyRunning(List<DownloadTaskItem> running)
    {
        var primary = running[0];

        IslandTitle.Text = running.Count > 1
            ? $"{primary.Title} · +{running.Count - 1}"
            : primary.Title;

        var status = string.IsNullOrWhiteSpace(primary.StatusMessage)
            ? Strings.DownloadTask_Running
            : primary.StatusMessage;

        IslandStatus.Text = string.IsNullOrWhiteSpace(primary.DownloadSpeedText)
            ? status
            : $"{status} · {primary.DownloadSpeedText}";

        var percent = running.Average(task => Math.Clamp(task.ProgressPercent, 0, 99));
        IslandPercent.Text = $"{percent:0}%";

        CheckGlyph.BeginAnimation(OpacityProperty, null);
        CheckGlyph.Opacity = 0;
        ArrowGlyph.Opacity = 1;

        UpdateRing(percent, RunningBrush);
        UpdateBar(percent);
    }

    private void ApplyFinished()
    {
        IslandTitle.Text = finishedTitle is null ? Strings.DownloadTask_Completed : finishedTitle;
        IslandPercent.Text = finishedSuccessfully ? "100%" : string.Empty;
        IslandStatus.Text = finishedSuccessfully ? Strings.DownloadTask_Completed : Strings.DownloadTask_Failed;

        ArrowGlyph.Opacity = finishedSuccessfully ? 0 : 1;

        CheckGlyph.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220))
        {
            BeginTime = TimeSpan.FromMilliseconds(80),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        });

        UpdateRing(100, finishedSuccessfully ? SuccessBrush : FailedBrush);
        UpdateBar(100);
    }

    private void UpdateRing(double percent, Brush brush)
    {
        var ratio = Math.Clamp(percent, 0, 100) / 100d;
        RingProgress.Stroke = brush;
        RingProgress.StrokeDashArray = new DoubleCollection
        {
            ratio * RingCircumferenceUnits,
            RingCircumferenceUnits
        };
    }

    private void UpdateBar(double percent)
    {
        var ratio = Math.Clamp(percent, 0, 100) / 100d;
        BarScale.BeginAnimation(
            ScaleTransform.ScaleXProperty,
            new DoubleAnimation(ratio, TimeSpan.FromMilliseconds(260))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            },
            HandoffBehavior.SnapshotAndReplace);
    }

    private void Open()
    {
        if (isOpen)
            return;

        isOpen = true;

        IslandHost.BeginAnimation(OpacityProperty, null);
        IslandSlide.BeginAnimation(TranslateTransform.YProperty, null);
        IslandScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        IslandScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        IslandHost.Opacity = 0;
        IslandSlide.Y = -26;
        IslandScale.ScaleX = 0.88;
        IslandScale.ScaleY = 0.88;

        IslandHost.BeginAnimation(
            OpacityProperty,
            new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(240))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            },
            HandoffBehavior.SnapshotAndReplace);

        IslandSlide.BeginAnimation(
            TranslateTransform.YProperty,
            new DoubleAnimation(-26, 0, TimeSpan.FromMilliseconds(460))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            },
            HandoffBehavior.SnapshotAndReplace);

        IslandScale.BeginAnimation(
            ScaleTransform.ScaleXProperty,
            new DoubleAnimation(0.88, 1, TimeSpan.FromMilliseconds(480))
            {
                EasingFunction = new BackEase { Amplitude = 0.16, EasingMode = EasingMode.EaseOut }
            },
            HandoffBehavior.SnapshotAndReplace);
        IslandScale.BeginAnimation(
            ScaleTransform.ScaleYProperty,
            new DoubleAnimation(0.88, 1, TimeSpan.FromMilliseconds(480))
            {
                EasingFunction = new BackEase { Amplitude = 0.16, EasingMode = EasingMode.EaseOut }
            },
            HandoffBehavior.SnapshotAndReplace);

        // 先以一颗小药丸的样子露头，再横向丝滑长开——灵动岛的节奏。
        After(TimeSpan.FromMilliseconds(260), Expand);
    }

    private void Expand()
    {
        if (!isOpen)
            return;

        IslandHost.BeginAnimation(
            WidthProperty,
            new DoubleAnimation(CollapsedWidth, ExpandedWidth, TimeSpan.FromMilliseconds(560))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            },
            HandoffBehavior.SnapshotAndReplace);

        IslandDetail.BeginAnimation(
            OpacityProperty,
            new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(320))
            {
                BeginTime = TimeSpan.FromMilliseconds(110),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            },
            HandoffBehavior.SnapshotAndReplace);

        BarTrack.BeginAnimation(
            OpacityProperty,
            new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(300))
            {
                BeginTime = TimeSpan.FromMilliseconds(160),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            },
            HandoffBehavior.SnapshotAndReplace);
    }

    private void Close()
    {
        if (!isOpen)
            return;

        isOpen = false;

        IslandDetail.BeginAnimation(
            OpacityProperty,
            new DoubleAnimation(IslandDetail.Opacity, 0, TimeSpan.FromMilliseconds(180))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            },
            HandoffBehavior.SnapshotAndReplace);

        BarTrack.BeginAnimation(
            OpacityProperty,
            new DoubleAnimation(BarTrack.Opacity, 0, TimeSpan.FromMilliseconds(160)),
            HandoffBehavior.SnapshotAndReplace);

        IslandHost.BeginAnimation(
            WidthProperty,
            new DoubleAnimation(ExpandedWidth, CollapsedWidth, TimeSpan.FromMilliseconds(340))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
            },
            HandoffBehavior.SnapshotAndReplace);

        After(TimeSpan.FromMilliseconds(280), FadeOut);
    }

    private void FadeOut()
    {
        if (isOpen)
            return;

        var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(260))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };

        fade.Completed += (_, _) => Reset();
        IslandHost.BeginAnimation(OpacityProperty, fade, HandoffBehavior.SnapshotAndReplace);

        IslandSlide.BeginAnimation(
            TranslateTransform.YProperty,
            new DoubleAnimation(0, -26, TimeSpan.FromMilliseconds(300))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            },
            HandoffBehavior.SnapshotAndReplace);

        IslandScale.BeginAnimation(
            ScaleTransform.ScaleXProperty,
            new DoubleAnimation(1, 0.9, TimeSpan.FromMilliseconds(280))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            },
            HandoffBehavior.SnapshotAndReplace);
        IslandScale.BeginAnimation(
            ScaleTransform.ScaleYProperty,
            new DoubleAnimation(1, 0.9, TimeSpan.FromMilliseconds(280))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            },
            HandoffBehavior.SnapshotAndReplace);
    }

    private void Reset()
    {
        if (isOpen)
            return;

        IslandHost.BeginAnimation(WidthProperty, null);
        IslandHost.Width = CollapsedWidth;

        IslandHost.BeginAnimation(OpacityProperty, null);
        IslandHost.Opacity = 0;

        IslandSlide.BeginAnimation(TranslateTransform.YProperty, null);
        IslandSlide.Y = -26;

        IslandScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        IslandScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        IslandScale.ScaleX = 0.88;
        IslandScale.ScaleY = 0.88;

        IslandDetail.BeginAnimation(OpacityProperty, null);
        IslandDetail.Opacity = 0;

        BarTrack.BeginAnimation(OpacityProperty, null);
        BarTrack.Opacity = 0;

        BarScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        BarScale.ScaleX = 0;
    }

    private void After(TimeSpan delay, Action action)
    {
        // 每次调度都用独立计时器，配合 isOpen 判断，快速连点时旧动画自然作废。
        var timer = new DispatcherTimer { Interval = delay };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            action();
        };
        timer.Start();
    }

    private void IslandSurface_OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (NavigateCommand?.CanExecute(NavigateParameter) == true)
            NavigateCommand.Execute(NavigateParameter);

        e.Handled = true;
    }

    private static Brush CreateBrush(string hex)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        return brush;
    }
}
