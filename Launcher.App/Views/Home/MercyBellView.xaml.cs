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
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Launcher.App.Media;
using Launcher.App.Resources;
using Launcher.App.ViewModels.Home;

namespace Launcher.App.Views.Home;

/// <summary>
/// 首页右下角的小木鱼。敲击手感全在这里：回弹、木槌摆动、涟漪、飘字和音效，
/// 计数与里程碑判定由 ViewModel 负责。
/// </summary>
public partial class MercyBellView : UserControl
{
    private static readonly Color WarmGold = Color.FromRgb(0xE8, 0xA8, 0x4C);

    private HomePageViewModel? viewModel;

    public MercyBellView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        DataContextChanged += OnDataContextChanged;
        ProgressTrack.SizeChanged += (_, _) => UpdateProgress();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Attach(DataContext as HomePageViewModel);
        UpdateProgress();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) => Detach();

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        Attach(e.NewValue as HomePageViewModel);
        UpdateProgress();
    }

    private void Attach(HomePageViewModel? target)
    {
        if (ReferenceEquals(viewModel, target))
            return;

        Detach();

        viewModel = target;
        if (viewModel is null)
            return;

        viewModel.MercyBellHit += ViewModel_OnMercyBellHit;
        viewModel.PropertyChanged += ViewModel_OnPropertyChanged;
    }

    private void Detach()
    {
        if (viewModel is null)
            return;

        viewModel.MercyBellHit -= ViewModel_OnMercyBellHit;
        viewModel.PropertyChanged -= ViewModel_OnPropertyChanged;
        viewModel = null;
    }

    private void ViewModel_OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(HomePageViewModel.MercyProgress))
            UpdateProgress();
    }

    private void UpdateProgress()
    {
        var width = ProgressTrack.ActualWidth;
        if (width <= 0 || viewModel is null)
        {
            ProgressFill.Width = 0;
            return;
        }

        var target = Math.Max(0, width * viewModel.MercyProgress);
        if (double.IsNaN(ProgressFill.Width) || Math.Abs(ProgressFill.Width - target) < 0.5)
            ProgressFill.Width = target;
        else
            ProgressFill.BeginAnimation(WidthProperty, new DoubleAnimation(target, TimeSpan.FromMilliseconds(220))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            });
    }

    private void BellSurface_OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (viewModel?.HitMercyBellCommand.CanExecute(null) != true)
            return;

        viewModel.HitMercyBellCommand.Execute(null);
        e.Handled = true;
    }

    private void ViewModel_OnMercyBellHit(object? sender, MercyBellHitEventArgs e)
    {
        MercyBellSound.Play(e.Count);
        PlayStrike();
        SpawnFloatingText();

        if (e.ReachedMilestone)
            PlayMilestone();

        UpdateProgress();
    }

    /// <summary>被敲中的那一下：身体压扁回弹，木槌往下压再抬起来。</summary>
    private void PlayStrike()
    {
        BellScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1, 0.93, TimeSpan.FromMilliseconds(70))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
            AutoReverse = true,
        });

        BellScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1, 0.9, TimeSpan.FromMilliseconds(70))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
            AutoReverse = true,
        });

        MalletRotate.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(-22, 8, TimeSpan.FromMilliseconds(90))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
            AutoReverse = true,
        });

        SpawnRipple();
    }

    private void SpawnRipple()
    {
        var center = GetBellCenter();

        var ring = new Ellipse
        {
            Width = 54,
            Height = 34,
            Stroke = new SolidColorBrush(WarmGold),
            StrokeThickness = 1.6,
            Opacity = 0.75,
            IsHitTestVisible = false,
            RenderTransformOrigin = new Point(0.5, 0.5),
        };

        Canvas.SetLeft(ring, center.X - 27);
        Canvas.SetTop(ring, center.Y - 17);
        EffectLayer.Children.Add(ring);

        var scale = new ScaleTransform(0.55, 0.55);
        ring.RenderTransform = scale;

        var grow = new DoubleAnimation(0.55, 1.75, TimeSpan.FromMilliseconds(420))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        };
        var fade = new DoubleAnimation(0.75, 0, TimeSpan.FromMilliseconds(420))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn },
        };

        fade.Completed += (_, _) => EffectLayer.Children.Remove(ring);
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);
        ring.BeginAnimation(OpacityProperty, fade);
    }

    /// <summary>把「+1」从木鱼身上往上抛。</summary>
    private void SpawnFloatingText()
    {
        var center = GetBellCenter();

        var text = new TextBlock
        {
            Text = "+1",
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(WarmGold),
            IsHitTestVisible = false,
            Effect = new DropShadowEffect
            {
                BlurRadius = 8,
                ShadowDepth = 1,
                Direction = 270,
                Color = Colors.Black,
                Opacity = 0.45,
            },
        };

        Canvas.SetLeft(text, center.X + 26);
        Canvas.SetTop(text, center.Y - 18);
        EffectLayer.Children.Add(text);

        var rise = new DoubleAnimation(0, -30, TimeSpan.FromMilliseconds(560))
        {
            EasingFunction = new QuarticEase { EasingMode = EasingMode.EaseOut },
        };
        var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(560))
        {
            BeginTime = TimeSpan.FromMilliseconds(120),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn },
        };

        var translate = new TranslateTransform();
        text.RenderTransform = translate;

        fade.Completed += (_, _) => EffectLayer.Children.Remove(text);
        translate.BeginAnimation(TranslateTransform.YProperty, rise);
        text.BeginAnimation(OpacityProperty, fade);
    }

    /// <summary>跨过台阶：木鱼亮一下，两圈金光扩散，八个光点飞出去，中间浮一行字。</summary>
    private void PlayMilestone()
    {
        var center = GetBellCenter();

        var glow = new DoubleAnimation(0, 0.9, TimeSpan.FromMilliseconds(180))
        {
            AutoReverse = true,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        };
        BellGlow.BeginAnimation(OpacityProperty, glow);

        BellScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1, 1.08, TimeSpan.FromMilliseconds(160))
        {
            EasingFunction = new BackEase { Amplitude = 0.4, EasingMode = EasingMode.EaseOut },
            AutoReverse = true,
        });
        BellScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1, 1.08, TimeSpan.FromMilliseconds(160))
        {
            EasingFunction = new BackEase { Amplitude = 0.4, EasingMode = EasingMode.EaseOut },
            AutoReverse = true,
        });

        SpawnHalo(center, 0, 78, 1180);
        SpawnHalo(center, 140, 96, 1240);

        for (var i = 0; i < 8; i++)
            SpawnSpark(center, i * 45 + Random.Shared.Next(-10, 10));

        SpawnBanner(center);
    }

    private void SpawnHalo(Point center, int delayMilliseconds, double size, int durationMilliseconds)
    {
        var halo = new Ellipse
        {
            Width = size,
            Height = size,
            Stroke = new SolidColorBrush(Color.FromRgb(0xFF, 0xC8, 0x5A)),
            StrokeThickness = 2,
            Opacity = 0,
            IsHitTestVisible = false,
            RenderTransformOrigin = new Point(0.5, 0.5),
        };

        Canvas.SetLeft(halo, center.X - size / 2);
        Canvas.SetTop(halo, center.Y - size / 2);
        EffectLayer.Children.Add(halo);

        var scale = new ScaleTransform(0.35, 0.35);
        halo.RenderTransform = scale;

        var grow = new DoubleAnimation(0.35, 1.35, TimeSpan.FromMilliseconds(durationMilliseconds))
        {
            BeginTime = TimeSpan.FromMilliseconds(delayMilliseconds),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        };
        // 一条关键帧时间轴搞定淡入淡出，两次 BeginAnimation 会互相覆盖。
        var opacity = new DoubleAnimationUsingKeyFrames
        {
            BeginTime = TimeSpan.FromMilliseconds(delayMilliseconds),
        };
        opacity.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        opacity.KeyFrames.Add(new EasingDoubleKeyFrame(
            0.85,
            KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(160)),
            new CubicEase { EasingMode = EasingMode.EaseOut }));
        opacity.KeyFrames.Add(new EasingDoubleKeyFrame(
            0,
            KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(durationMilliseconds)),
            new QuadraticEase { EasingMode = EasingMode.EaseIn }));

        opacity.Completed += (_, _) => EffectLayer.Children.Remove(halo);
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);
        halo.BeginAnimation(OpacityProperty, opacity);
    }

    private void SpawnSpark(Point center, double angleDegrees)
    {
        const double distance = 62;
        var size = Random.Shared.NextDouble() * 3 + 3;

        var spark = new Ellipse
        {
            Width = size,
            Height = size,
            Fill = new SolidColorBrush(Color.FromRgb(0xFF, 0xD8, 0x8A)),
            Opacity = 0,
            IsHitTestVisible = false,
        };

        Canvas.SetLeft(spark, center.X - size / 2);
        Canvas.SetTop(spark, center.Y - size / 2);
        EffectLayer.Children.Add(spark);

        var radians = angleDegrees * Math.PI / 180;
        var translate = new TranslateTransform();
        spark.RenderTransform = translate;

        var flyX = new DoubleAnimation(0, Math.Cos(radians) * distance, TimeSpan.FromMilliseconds(720))
        {
            EasingFunction = new QuarticEase { EasingMode = EasingMode.EaseOut },
        };
        var flyY = new DoubleAnimation(0, Math.Sin(radians) * distance + 12, TimeSpan.FromMilliseconds(720))
        {
            EasingFunction = new QuarticEase { EasingMode = EasingMode.EaseOut },
        };
        var fade = new DoubleAnimation(0.95, 0, TimeSpan.FromMilliseconds(720))
        {
            BeginTime = TimeSpan.FromMilliseconds(120),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn },
        };

        fade.Completed += (_, _) => EffectLayer.Children.Remove(spark);
        translate.BeginAnimation(TranslateTransform.XProperty, flyX);
        translate.BeginAnimation(TranslateTransform.YProperty, flyY);
        spark.BeginAnimation(OpacityProperty, fade);
    }

    private void SpawnBanner(Point center)
    {
        var banner = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(0xE6, 0x2B, 0x1D, 0x0C)),
            CornerRadius = new CornerRadius(9),
            Padding = new Thickness(11, 5, 11, 5),
            Opacity = 0,
            IsHitTestVisible = false,
            Child = new TextBlock
            {
                Text = Strings.Home_MercyBellReached,
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xD9, 0x94)),
            },
        };

        banner.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var width = banner.DesiredSize.Width;

        Canvas.SetLeft(banner, center.X - width / 2);
        Canvas.SetTop(banner, center.Y - 66);
        EffectLayer.Children.Add(banner);

        var transform = new TransformGroup();
        transform.Children.Add(new ScaleTransform(0.86, 0.86));
        transform.Children.Add(new TranslateTransform(0, 8));
        banner.RenderTransformOrigin = new Point(0.5, 0.5);
        banner.RenderTransform = transform;

        var scale = (ScaleTransform)transform.Children[0];
        var offset = (TranslateTransform)transform.Children[1];

        var rise = new DoubleAnimation(8, -10, TimeSpan.FromMilliseconds(1400))
        {
            EasingFunction = new QuarticEase { EasingMode = EasingMode.EaseOut },
        };

        var opacity = new DoubleAnimationUsingKeyFrames();
        opacity.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        opacity.KeyFrames.Add(new EasingDoubleKeyFrame(
            1,
            KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(180)),
            new CubicEase { EasingMode = EasingMode.EaseOut }));
        opacity.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1080))));
        opacity.KeyFrames.Add(new EasingDoubleKeyFrame(
            0,
            KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1400)),
            new QuadraticEase { EasingMode = EasingMode.EaseIn }));

        opacity.Completed += (_, _) => EffectLayer.Children.Remove(banner);

        banner.BeginAnimation(OpacityProperty, opacity);
        offset.BeginAnimation(TranslateTransform.YProperty, rise);
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.86, 1, TimeSpan.FromMilliseconds(320))
        {
            EasingFunction = new BackEase { Amplitude = 0.35, EasingMode = EasingMode.EaseOut },
        });
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.86, 1, TimeSpan.FromMilliseconds(320))
        {
            EasingFunction = new BackEase { Amplitude = 0.35, EasingMode = EasingMode.EaseOut },
        });
    }

    /// <summary>木鱼图形中心在特效层坐标系里的位置。</summary>
    private Point GetBellCenter()
    {
        if (BellHost.ActualWidth <= 0)
            return new Point(64, 58);

        try
        {
            var point = BellHost.TransformToVisual(EffectLayer)
                .Transform(new Point(BellHost.ActualWidth / 2, BellHost.ActualHeight * 0.62));
            return point;
        }
        catch (InvalidOperationException)
        {
            // 还没进可视化树时给个居中值，不影响后续动画。
            return new Point(64, 58);
        }
    }
}
