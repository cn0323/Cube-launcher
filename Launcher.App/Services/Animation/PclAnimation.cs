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

// 缓动函数与逐控件错开的进出场节奏移植自 Plain Craft Launcher 2（PCL2）的公开源码：
//   https://github.com/Meloong-Git/PCL
//   参考：Plain Craft Launcher 2/Modules/Base/ModAnimation.vb（AniEase* 系列）
//        Plain Craft Launcher 2/Pages/MyPageRight.vb（TriggerEnterAnimation / TriggerExitAnimation）
// 这里仅以 C#/WPF 重新表达动画参数，与 PCL 官方无关。

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Launcher.App.Controls;

namespace Launcher.App.Services.Animation;

/// <summary>PCL2 缓动强度：数值越大，曲线越“硬”。</summary>
public enum PclAniEasePower
{
    Weak = 2,
    Middle = 3,
    Strong = 4,
    ExtraStrong = 5
}

/// <summary>PCL2 缓动基类，直接实现 WPF 的 <see cref="IEasingFunction"/>。</summary>
public abstract class PclEase : IEasingFunction
{
    public double Ease(double normalizedTime) => GetValue(normalizedTime);

    protected internal abstract double GetValue(double t);

    public virtual double GetDelta(double t1, double t0) => GetValue(t1) - GetValue(t0);

    protected static double Clamp01(double t) => t < 0d ? 0d : t > 1d ? 1d : t;
}

/// <summary>线性，无缓动。</summary>
public sealed class PclEaseLinear : PclEase
{
    protected internal override double GetValue(double t) => Clamp01(t);
}

/// <summary>平滑开始。</summary>
public sealed class PclEaseInFluent : PclEase
{
    private readonly double power;

    public PclEaseInFluent(PclAniEasePower power = PclAniEasePower.Middle)
    {
        this.power = (int)power;
    }

    protected internal override double GetValue(double t) => Math.Pow(Clamp01(t), power);
}

/// <summary>平滑结束。</summary>
public sealed class PclEaseOutFluent : PclEase
{
    private readonly double power;

    public PclEaseOutFluent(PclAniEasePower power = PclAniEasePower.Middle)
    {
        this.power = (int)power;
    }

    protected internal override double GetValue(double t) => 1d - Math.Pow(1d - Clamp01(t), power);
}

/// <summary>渐入渐出组合。</summary>
public sealed class PclEaseInout : PclEase
{
    private readonly PclEase easeIn;
    private readonly PclEase easeOut;
    private readonly double easeInPercent;

    public PclEaseInout(PclEase easeIn, PclEase easeOut, double easeInPercent = 0.5d)
    {
        this.easeIn = easeIn;
        this.easeOut = easeOut;
        this.easeInPercent = easeInPercent;
    }

    protected internal override double GetValue(double t)
    {
        if (t < easeInPercent)
            return easeInPercent * easeIn.GetValue(t / easeInPercent);

        return (1d - easeInPercent) * easeOut.GetValue((t - easeInPercent) / (1d - easeInPercent)) + easeInPercent;
    }
}

/// <summary>平滑开始与结束。</summary>
public sealed class PclEaseInoutFluent : PclEase
{
    private readonly PclEaseInout ease;

    public PclEaseInoutFluent(PclAniEasePower power = PclAniEasePower.Middle, double middle = 0.5d)
    {
        ease = new PclEaseInout(new PclEaseInFluent(power), new PclEaseOutFluent(power), middle);
    }

    protected internal override double GetValue(double t) => ease.GetValue(t);
}

/// <summary>以特定初速度开始的平滑结束。</summary>
public sealed class PclEaseOutFluentWithInitial : PclEase
{
    private readonly double alpha;

    public PclEaseOutFluentWithInitial(double initialPixelPerSecond, double totalSecond, double totalDistance)
    {
        var normalizedInitialSpeed = initialPixelPerSecond * totalSecond / totalDistance;
        alpha = Math.Max(0d, normalizedInitialSpeed - 1d);
    }

    protected internal override double GetValue(double t)
    {
        var percent = Clamp01(t);
        if (alpha == 0d)
            return percent;

        return (alpha + 1d) * percent / (1d + alpha * percent);
    }
}

/// <summary>回弹开始，有效时间为前 1/3。</summary>
public sealed class PclEaseInBack : PclEase
{
    private readonly double power;

    public PclEaseInBack(PclAniEasePower power = PclAniEasePower.Middle)
    {
        this.power = 3d - (int)power * 0.5d;
    }

    protected internal override double GetValue(double t)
    {
        t = Clamp01(t);
        return Math.Pow(t, power) * Math.Cos(1.5d * Math.PI * (1d - t));
    }
}

/// <summary>回弹结束，有效时间为后 1/3。</summary>
public sealed class PclEaseOutBack : PclEase
{
    private readonly double power;

    public PclEaseOutBack(PclAniEasePower power = PclAniEasePower.Middle)
    {
        this.power = 3d - (int)power * 0.5d;
    }

    protected internal override double GetValue(double t)
    {
        t = Clamp01(t);
        return 1d - Math.Pow(1d - t, power) * Math.Cos(1.5d * Math.PI * t);
    }
}

/// <summary>回弹开始，短平滑结束。</summary>
public sealed class PclEaseInCar : PclEase
{
    private readonly PclEaseInout ease;

    public PclEaseInCar(double middle = 0.7d, PclAniEasePower power = PclAniEasePower.Middle)
    {
        ease = new PclEaseInout(new PclEaseInBack(power), new PclEaseOutFluent(power), middle);
    }

    protected internal override double GetValue(double t) => ease.GetValue(t);
}

/// <summary>短平滑开始，回弹结束。</summary>
public sealed class PclEaseOutCar : PclEase
{
    private readonly PclEaseInout ease;

    public PclEaseOutCar(double middle = 0.3d, PclAniEasePower power = PclAniEasePower.Middle)
    {
        ease = new PclEaseInout(new PclEaseInFluent(power), new PclEaseOutBack(power), middle);
    }

    protected internal override double GetValue(double t) => ease.GetValue(t);
}

/// <summary>弹簧开始，约在 60% 到达最小值。</summary>
public sealed class PclEaseInElastic : PclEase
{
    private readonly int p;

    public PclEaseInElastic(PclAniEasePower power = PclAniEasePower.Middle)
    {
        p = (int)power + 4;
    }

    protected internal override double GetValue(double t)
    {
        t = Clamp01(t);
        return Math.Pow(t, (p - 1) * 0.25d) * Math.Cos((p - 3.5d) * Math.PI * Math.Pow(1d - t, 1.5d));
    }
}

/// <summary>弹簧结束，约在 40% 到达最大值。</summary>
public sealed class PclEaseOutElastic : PclEase
{
    private readonly int p;

    public PclEaseOutElastic(PclAniEasePower power = PclAniEasePower.Middle)
    {
        p = (int)power + 4;
    }

    protected internal override double GetValue(double t)
    {
        t = 1d - Clamp01(t);
        return 1d - Math.Pow(t, (p - 1) * 0.25d) * Math.Cos((p - 3.5d) * Math.PI * Math.Pow(1d - t, 1.5d));
    }
}

/// <summary>
/// PCL2 右侧页面控件进场时纵向位移的合成曲线：
/// 控件从 -16px 出发，250ms 内按 OutFluent 下移 5px，350ms 内按 OutBack 下移 11px 回落原位。
/// </summary>
internal sealed class PclPageEnterSlideEase : IEasingFunction
{
    private static readonly PclEase OutFluent = new PclEaseOutFluent(PclAniEasePower.Middle);
    private static readonly PclEase OutBack = new PclEaseOutBack(PclAniEasePower.Middle);

    public double Ease(double normalizedTime)
    {
        var t = normalizedTime < 0d ? 0d : normalizedTime > 1d ? 1d : normalizedTime;
        var elapsedMs = t * 350d;
        var first = OutFluent.Ease(Math.Clamp(elapsedMs / 250d, 0d, 1d));
        var second = OutBack.Ease(t);
        return (5d * first + 11d * second) / 16d;
    }
}

/// <summary>一次 PCL2 风格进入/退出动画的句柄；释放时把参与动画的控件恢复到动画前的局部状态。</summary>
public sealed class PclAnimScope : IDisposable
{
    private readonly List<TrackedElement> tracked = new();
    private readonly bool isExit;
    private bool disposed;

    internal PclAnimScope(bool isExit)
    {
        this.isExit = isExit;
    }

    /// <summary>该批动画中最晚结束的时长（毫秒），包含逐项延迟。</summary>
    public double TotalDurationMs { get; internal set; }

    internal void TrackEnter(FrameworkElement element, int delayMs, bool animateOpacity, bool animateTranslate)
    {
        var entry = Capture(element);
        tracked.Add(entry);
        entry.Pending = (animateOpacity ? 1 : 0) + (animateTranslate ? 1 : 0);
        if (entry.Pending == 0)
            return;

        if (animateOpacity)
            StartEnterOpacity(entry, delayMs);
        if (animateTranslate)
            StartEnterTranslate(entry, delayMs);
    }

    internal void TrackExit(FrameworkElement element, int delayMs, bool animateOpacity, bool animateTranslate)
    {
        var entry = Capture(element);
        tracked.Add(entry);
        entry.Pending = (animateOpacity ? 1 : 0) + (animateTranslate ? 1 : 0);
        if (entry.Pending == 0)
            return;

        if (animateOpacity)
            StartExitOpacity(entry, delayMs);
        if (animateTranslate)
            StartExitTranslate(entry, delayMs);
    }

    private static TrackedElement Capture(FrameworkElement element)
    {
        var localOpacity = element.ReadLocalValue(UIElement.OpacityProperty);
        var localTransform = element.ReadLocalValue(UIElement.RenderTransformProperty);
        return new TrackedElement
        {
            Element = element,
            HadLocalOpacity = localOpacity != DependencyProperty.UnsetValue,
            OriginalLocalOpacity = localOpacity is double value ? value : element.Opacity,
            HadLocalTransform = localTransform != DependencyProperty.UnsetValue,
            OriginalTransform = localTransform as Transform ?? element.RenderTransform
        };
    }

    private void StartEnterOpacity(TrackedElement entry, int delayMs)
    {
        // delay 期间基值保持 0，动画开始后由 0 淡入到原透明度；HoldEnd 保证到点前不会闪回基值。
        entry.Element.BeginAnimation(UIElement.OpacityProperty, null);
        entry.Element.Opacity = 0d;
        var animation = new DoubleAnimation
        {
            From = 0d,
            To = entry.OriginalLocalOpacity,
            Duration = TimeSpan.FromMilliseconds(PclPageAnimator.EnterOpacityMs),
            BeginTime = TimeSpan.FromMilliseconds(delayMs),
            EasingFunction = new PclEaseOutFluent(PclAniEasePower.Weak),
            FillBehavior = FillBehavior.HoldEnd
        };
        animation.Completed += (_, _) => CompleteEnterOpacity(entry);
        entry.Element.BeginAnimation(UIElement.OpacityProperty, animation, HandoffBehavior.SnapshotAndReplace);
    }

    private void CompleteEnterOpacity(TrackedElement entry)
    {
        if (disposed)
            return;

        entry.Element.BeginAnimation(UIElement.OpacityProperty, null);
        RestoreOpacity(entry);
        CompletePart(entry);
    }

    private void StartEnterTranslate(TrackedElement entry, int delayMs)
    {
        var translate = AttachTranslate(entry, PclPageAnimator.EnterSlideFrom);
        entry.Translate = translate;
        var animation = new DoubleAnimation
        {
            From = PclPageAnimator.EnterSlideFrom,
            To = 0d,
            Duration = TimeSpan.FromMilliseconds(PclPageAnimator.EnterTranslateMs),
            BeginTime = TimeSpan.FromMilliseconds(delayMs),
            EasingFunction = new PclPageEnterSlideEase(),
            FillBehavior = FillBehavior.HoldEnd
        };
        animation.Completed += (_, _) => CompleteEnterTranslate(entry);
        translate.BeginAnimation(TranslateTransform.YProperty, animation, HandoffBehavior.SnapshotAndReplace);
    }

    private void CompleteEnterTranslate(TrackedElement entry)
    {
        if (disposed)
            return;

        entry.Translate?.BeginAnimation(TranslateTransform.YProperty, null);
        RestoreTransform(entry);
        CompletePart(entry);
    }

    private void CompletePart(TrackedElement entry)
    {
        if (entry.Pending > 0)
            entry.Pending--;
    }

    private void StartExitOpacity(TrackedElement entry, int delayMs)
    {
        var from = entry.Element.Opacity;
        var animation = new DoubleAnimation
        {
            From = from,
            To = 0d,
            Duration = TimeSpan.FromMilliseconds(PclPageAnimator.ExitOpacityMs),
            BeginTime = TimeSpan.FromMilliseconds(delayMs),
            EasingFunction = new PclEaseLinear(),
            FillBehavior = FillBehavior.HoldEnd
        };
        entry.Element.BeginAnimation(UIElement.OpacityProperty, animation, HandoffBehavior.SnapshotAndReplace);
    }

    private void StartExitTranslate(TrackedElement entry, int delayMs)
    {
        var translate = AttachTranslate(entry, 0d);
        entry.Translate = translate;
        var animation = new DoubleAnimation
        {
            From = 0d,
            To = -PclPageAnimator.ExitSlideDistance,
            Duration = TimeSpan.FromMilliseconds(PclPageAnimator.ExitTranslateMs),
            BeginTime = TimeSpan.FromMilliseconds(delayMs),
            EasingFunction = new PclEaseLinear(),
            FillBehavior = FillBehavior.HoldEnd
        };
        translate.BeginAnimation(TranslateTransform.YProperty, animation, HandoffBehavior.SnapshotAndReplace);
    }

    private static TranslateTransform AttachTranslate(TrackedElement entry, double startY)
    {
        var translate = new TranslateTransform(0d, startY);
        var original = entry.OriginalTransform;
        if (original is null || ReferenceEquals(original, Transform.Identity))
        {
            entry.Element.RenderTransform = translate;
            return translate;
        }

        var group = new TransformGroup();
        group.Children.Add(original);
        group.Children.Add(translate);
        entry.Element.RenderTransform = group;
        return translate;
    }

    private static void RestoreOpacity(TrackedElement entry)
    {
        if (entry.HadLocalOpacity)
            entry.Element.Opacity = entry.OriginalLocalOpacity;
        else
            entry.Element.ClearValue(UIElement.OpacityProperty);
    }

    private static void RestoreTransform(TrackedElement entry)
    {
        if (entry.HadLocalTransform)
            entry.Element.RenderTransform = entry.OriginalTransform;
        else
            entry.Element.ClearValue(UIElement.RenderTransformProperty);
    }

    public void Dispose()
    {
        if (disposed)
            return;

        disposed = true;
        foreach (var entry in tracked)
        {
            entry.Element.BeginAnimation(UIElement.OpacityProperty, null);
            RestoreOpacity(entry);
            entry.Translate?.BeginAnimation(TranslateTransform.YProperty, null);
            if (entry.Translate is not null)
                RestoreTransform(entry);
        }

        tracked.Clear();
    }

    private sealed class TrackedElement
    {
        public FrameworkElement Element = null!;
        public bool HadLocalOpacity;
        public double OriginalLocalOpacity;
        public bool HadLocalTransform;
        public Transform? OriginalTransform;
        public TranslateTransform? Translate;
        public int Pending;
    }
}

/// <summary>PCL2 风格页面/内容进入与退出动画的入口。</summary>
public static class PclPageAnimator
{
    internal const double EnterOpacityMs = 100d;
    internal const double EnterTranslateMs = 350d;
    internal const double EnterSlideFrom = -16d;
    internal const double EnterStaggerMs = 25d;
    internal const double EnterMaxStaggerMs = 600d;

    internal const double ExitOpacityMs = 70d;
    internal const double ExitTranslateMs = 70d;
    internal const double ExitSlideDistance = 6d;
    internal const double ExitStaggerMs = 15d;
    internal const double ExitMaxStaggerMs = 450d;

    internal const int MaxAnimatedElements = 48;

    /// <summary>PCL2 右侧页面逐项进入：淡入 + 由上方回弹归位，逐项错开。</summary>
    public static PclAnimScope BeginEnter(FrameworkElement root, int baseDelayMs = 0, bool includeRoot = false)
    {
        var scope = new PclAnimScope(isExit: false);
        var elements = CollectAnimatableElements(root, includeRoot);
        if (elements.Count == 0)
            return scope;

        var stagger = ComputeStagger(elements.Count, EnterStaggerMs, EnterMaxStaggerMs);
        var maxEnd = baseDelayMs;
        for (var index = 0; index < elements.Count; index++)
        {
            var delay = baseDelayMs + (int)Math.Round(index * stagger);
            scope.TrackEnter(elements[index], delay, animateOpacity: true, animateTranslate: true);
            maxEnd = Math.Max(maxEnd, delay + (int)EnterTranslateMs);
        }

        scope.TotalDurationMs = maxEnd;
        return scope;
    }

    /// <summary>PCL2 右侧页面逐项退出：快速淡出并上移，逐项错开。</summary>
    public static PclAnimScope BeginExit(FrameworkElement root, int baseDelayMs = 0, bool includeRoot = false)
    {
        var scope = new PclAnimScope(isExit: true);
        var elements = CollectAnimatableElements(root, includeRoot);
        if (elements.Count == 0)
            return scope;

        var stagger = ComputeStagger(elements.Count, ExitStaggerMs, ExitMaxStaggerMs);
        var maxEnd = baseDelayMs;
        for (var index = 0; index < elements.Count; index++)
        {
            var delay = baseDelayMs + (int)Math.Round(index * stagger);
            scope.TrackExit(elements[index], delay, animateOpacity: true, animateTranslate: true);
            maxEnd = Math.Max(maxEnd, delay + (int)ExitTranslateMs);
        }

        scope.TotalDurationMs = maxEnd;
        return scope;
    }

    private static double ComputeStagger(int count, double preferredMs, double maxTotalMs)
    {
        if (count <= 1)
            return 0d;

        return Math.Min(preferredMs, maxTotalMs / (count - 1));
    }

    /// <summary>
    /// 按 PCL2 的收集思路挑选动画单元：文本、按钮、列表/框架控件各自作为一个整体，
    /// 容器只向下展开，避免把虚拟化列表里的每一行都当成独立动画项。
    /// </summary>
    public static IReadOnlyList<FrameworkElement> CollectAnimatableElements(FrameworkElement root, bool includeRoot = false)
    {
        var result = new List<FrameworkElement>();
        if (includeRoot)
            Visit(root, result, 0);
        else
            CollectChildren(root, result, 0);
        return result;
    }

    private static void CollectChildren(DependencyObject root, List<FrameworkElement> result, int depth)
    {
        if (result.Count >= MaxAnimatedElements || depth > 48)
            return;

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count && result.Count < MaxAnimatedElements; index++)
        {
            if (VisualTreeHelper.GetChild(root, index) is FrameworkElement child)
                Visit(child, result, depth + 1);
        }
    }

    private static void Visit(FrameworkElement element, List<FrameworkElement> result, int depth)
    {
        if (result.Count >= MaxAnimatedElements || depth > 48)
            return;

        if (element.Visibility != Visibility.Visible)
            return;

        if (element is SvgIcon or Image)
            return;

        if (element is ListPageFrame
            or TextBlock
            or ButtonBase
            or ItemsControl
            or TextBoxBase
            or PasswordBox
            or Slider
            or ProgressBar
            or ScrollBar)
        {
            result.Add(element);
            return;
        }

        if (element is Window)
            return;

        // 容器（面板、边框、内容宿主、滚动区、内嵌 UserControl）只负责向下查找动画单元。
        CollectChildren(element, result, depth + 1);
    }
}
