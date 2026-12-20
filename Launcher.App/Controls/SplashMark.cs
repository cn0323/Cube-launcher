using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Launcher.App.Controls;

/// <summary>
/// 启动加载标志：四片半透明花瓣（相隔 45°）+ 一条绕中心旋转的弧线。
/// 直接按 96x96 设计坐标在 OnRender 中绘制，和 Linux 版 / Cube APP 的加载标志完全一致。
/// </summary>
public sealed class SplashMark : FrameworkElement
{
    public static readonly DependencyProperty ArcAngleProperty = DependencyProperty.Register(
        nameof(ArcAngle), typeof(double), typeof(SplashMark),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty MarkBrushProperty = DependencyProperty.Register(
        nameof(MarkBrush), typeof(Brush), typeof(SplashMark),
        new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender));

    private bool hasAnimated;

    public SplashMark()
    {
        Loaded += (_, _) =>
        {
            if (hasAnimated) return;
            hasAnimated = true;
            BeginAnimation(ArcAngleProperty, new DoubleAnimation(0, 360, TimeSpan.FromSeconds(1.05))
            {
                RepeatBehavior = RepeatBehavior.Forever,
            });
        };
    }

    public double ArcAngle
    {
        get => (double)GetValue(ArcAngleProperty);
        set => SetValue(ArcAngleProperty, value);
    }

    public Brush MarkBrush
    {
        get => (Brush)GetValue(MarkBrushProperty);
        set => SetValue(MarkBrushProperty, value);
    }

    protected override void OnRender(DrawingContext dc)
    {
        var brush = MarkBrush;
        if (brush is null || ActualWidth <= 0 || ActualHeight <= 0)
            return;

        var scale = Math.Min(ActualWidth, ActualHeight) / 96.0;
        dc.PushTransform(new ScaleTransform(scale, scale));

        // 四片花瓣：向外平移 13px 后绕 (48,48) 旋转 i*45°
        dc.PushOpacity(0.13);
        for (var i = 0; i < 4; i++)
        {
            dc.PushTransform(new TranslateTransform(48, 48));
            dc.PushTransform(new RotateTransform(i * 45.0));
            dc.PushTransform(new TranslateTransform(13, 0));
            dc.DrawRoundedRectangle(brush, null, new Rect(-23, -7.5, 46, 15), 7.5, 7.5);
            dc.Pop();
            dc.Pop();
            dc.Pop();
        }
        dc.Pop(); // opacity

        // 弧线：半径 27 的半圆，绕圆心按 ArcAngle 旋转
        var arc = new StreamGeometry();
        using (var geo = arc.Open())
        {
            geo.BeginFigure(new Point(0, -27), false, false);
            geo.ArcTo(new Point(0, 27), new Size(27, 27), 0, false, SweepDirection.Counterclockwise, true, false);
        }
        arc.Freeze();

        var pen = new Pen(brush, 5)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round,
        };

        dc.PushTransform(new RotateTransform(ArcAngle));
        dc.PushTransform(new TranslateTransform(48, 48));
        dc.DrawGeometry(null, pen, arc);
        dc.Pop();
        dc.Pop();

        dc.Pop(); // scale
    }
}
