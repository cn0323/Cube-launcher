using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace CubeLauncher.Linux;

/// <summary>
/// 全启动器统一的加载标志：四片半透明花瓣（相隔 45°）+ 一条绕中心旋转的弧线。
/// 直接在 Render 里按 96x96 的设计坐标绘制，避免不同 XAML 布局引擎对
/// Path/变换原点解释不一致导致的错位。
/// </summary>
public sealed class SplashMark : Control
{
    public static readonly StyledProperty<double> ArcAngleProperty =
        AvaloniaProperty.Register<SplashMark, double>(nameof(ArcAngle));

    public double ArcAngle
    {
        get => GetValue(ArcAngleProperty);
        set => SetValue(ArcAngleProperty, value);
    }

    static SplashMark()
    {
        AffectsRender<SplashMark>(ArcAngleProperty);
    }

    private static readonly SolidColorBrush PetalBrush = new(Color.FromArgb(0x24, 0xFF, 0xFF, 0xFF));
    private static readonly SolidColorBrush ArcBrush = new(Color.FromRgb(0xF2, 0xF6, 0xFC));
    private static readonly Pen ArcPen = new(ArcBrush, 5, null, PenLineCap.Round, PenLineJoin.Round);

    public override void Render(DrawingContext context)
    {
        // 设计稿为 96x96，原点在左上角；整体等比缩放到控件尺寸
        var scale = Math.Min(Bounds.Width, Bounds.Height) / 96.0;
        if (scale <= 0) return;

        var baseTransform = Matrix.CreateScale(scale, scale);

        // 四片花瓣：先绕自身中心构建 46x15 的圆角胶囊，再绕 (48,48) 旋转 i*45°
        var pill = new RectangleGeometry(new Rect(-23, -7.5, 46, 15), 7.5, 7.5);
        for (var i = 0; i < 4; i++)
        {
            var angle = i * 45.0 * Math.PI / 180.0;
            var m = Matrix.CreateTranslation(13, 0)
                    * Matrix.CreateRotation(angle)
                    * Matrix.CreateTranslation(48, 48);
            using (context.PushTransform(m * baseTransform))
            {
                context.DrawGeometry(PetalBrush, null, pill);
            }
        }

        // 弧线：以 (48,48) 为圆心、半径 27 的右半圆，按 ArcAngle 旋转
        var arc = new StreamGeometry();
        using (var geo = arc.Open())
        {
            geo.BeginFigure(new Point(0, -27), false);
            geo.ArcTo(new Point(0, 27), new Size(27, 27), 0, false, SweepDirection.CounterClockwise);
            geo.EndFigure(false);
        }

        var arcAngle = ArcAngle * Math.PI / 180.0;
        var arcTransform = Matrix.CreateRotation(arcAngle) * Matrix.CreateTranslation(48, 48);
        using (context.PushTransform(arcTransform * baseTransform))
        {
            context.DrawGeometry(null, ArcPen, arc);
        }
    }
}
