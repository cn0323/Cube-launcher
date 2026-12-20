/*
 * Cube Launcher
 * Copyright (C) 2026 重念
 * SPDX-License-Identifier: GPL-3.0-only
 */

using Launcher.App.Resources;

namespace Launcher.App.Services;

/// <summary>
/// 根据当前日期返回正在进行的节日。固定日期节日按公历匹配；
/// 春节与中秋按内置的年份日期表匹配（覆盖近年，未收录年份回退到无节日）。
/// 每个节日都有前后几天的窗口期，让节日菜单不会只在一天里闪现。
/// </summary>
public static class FestivalService
{
    private sealed record FestivalRule(
        string Id,
        string NameKey,
        string GreetingKey,
        string Emoji,
        string AccentHex,
        int StartMonth, int StartDay, int StartSpan,
        int EndMonth, int EndDay, int EndSpan);

    // 农历节日的公历日期表（春节 / 中秋），仅收录近年，未收录年份返回 null。
    private static readonly Dictionary<int, (string SpringFestival, string MidAutumn)> LunarDates = new()
    {
        [2024] = ("2024-02-10", "2024-09-17"),
        [2025] = ("2025-01-29", "2025-10-06"),
        [2026] = ("2026-02-17", "2026-09-25"),
        [2027] = ("2027-02-06", "2027-09-15"),
        [2028] = ("2028-01-26", "2028-10-03"),
        [2029] = ("2029-02-13", "2029-09-22"),
        [2030] = ("2030-02-03", "2030-09-12"),
    };

    private static readonly FestivalRule[] Rules =
    [
        new("christmas", nameof(Strings.Festival_ChristmasName), nameof(Strings.Festival_ChristmasGreeting),
            "🎄", "#E11D48", 12, 18, 0, 12, 26, 0),
        new("newyear", nameof(Strings.Festival_NewYearName), nameof(Strings.Festival_NewYearGreeting),
            "🎉", "#6366F1", 12, 30, 0, 1, 3, 0),
        new("valentines", nameof(Strings.Festival_ValentinesName), nameof(Strings.Festival_ValentinesGreeting),
            "❤️", "#EC4899", 2, 12, 0, 2, 16, 0),
        new("aprilfools", nameof(Strings.Festival_AprilFoolsName), nameof(Strings.Festival_AprilFoolsGreeting),
            "🃏", "#8B5CF6", 4, 1, 0, 4, 1, 0),
        new("labor", nameof(Strings.Festival_LaborDayName), nameof(Strings.Festival_LaborDayGreeting),
            "🔨", "#F97316", 5, 1, 0, 5, 3, 0),
        new("childrens", nameof(Strings.Festival_ChildrensDayName), nameof(Strings.Festival_ChildrensDayGreeting),
            "🎈", "#22C55E", 6, 1, 0, 6, 1, 0),
        new("national", nameof(Strings.Festival_NationalDayName), nameof(Strings.Festival_NationalDayGreeting),
            "🇨🇳", "#EF4444", 10, 1, 0, 10, 7, 0),
        new("halloween", nameof(Strings.Festival_HalloweenName), nameof(Strings.Festival_HalloweenGreeting),
            "🎃", "#F97316", 10, 29, 0, 11, 1, 0),
    ];

    /// <summary>返回当前日期对应的节日；没有节日时返回 null。</summary>
    public static FestivalInfo? GetCurrentFestival(DateTime? now = null)
    {
        var today = (now ?? DateTime.Today).Date;

        // 固定日期节日（含跨年窗口）
        foreach (var rule in Rules)
        {
            if (IsInRange(today, rule))
                return Build(rule);
        }

        // 农历节日
        if (LunarDates.TryGetValue(today.Year, out var lunar))
        {
            if (TryParse(lunar.SpringFestival, out var spring) && IsNear(today, spring, 2, 3))
                return BuildLunar("springfestival", nameof(Strings.Festival_SpringFestivalName),
                    nameof(Strings.Festival_SpringFestivalGreeting), "🧧", "#DC2626", spring);
            if (TryParse(lunar.MidAutumn, out var mid) && IsNear(today, mid, 1, 2))
                return BuildLunar("midautumn", nameof(Strings.Festival_MidAutumnName),
                    nameof(Strings.Festival_MidAutumnGreeting), "🌕", "#D97706", mid);
        }

        return null;
    }

    private static FestivalInfo Build(FestivalRule rule) => new()
    {
        Id = rule.Id,
        Name = GetString(rule.NameKey),
        Greeting = GetString(rule.GreetingKey),
        Emoji = rule.Emoji,
        AccentHex = rule.AccentHex,
        ThemeSource = $"pack://application:,,,/CubeLauncher_x64;component/Resources/Themes/Festivals/{rule.Id}.xaml"
    };

    private static FestivalInfo BuildLunar(string id, string nameKey, string greetingKey, string emoji, string accent, DateTime _) => new()
    {
        Id = id,
        Name = GetString(nameKey),
        Greeting = GetString(greetingKey),
        Emoji = emoji,
        AccentHex = accent,
        ThemeSource = $"pack://application:,,,/CubeLauncher_x64;component/Resources/Themes/Festivals/{id}.xaml"
    };

    private static string GetString(string key) => Strings.ForKey(key);

    private static bool IsInRange(DateTime date, FestivalRule rule)
    {
        var start = new DateOnly(date.Year, rule.StartMonth, rule.StartDay).AddDays(-rule.StartSpan);
        var end = new DateOnly(date.Year, rule.EndMonth, rule.EndDay).AddDays(rule.EndSpan);
        // 跨年：结束月小于开始月时，结束年份 +1（元旦窗口 12/30 → 次年 1/3）。
        if (rule.EndMonth < rule.StartMonth)
            end = new DateOnly(date.Year + 1, rule.EndMonth, rule.EndDay).AddDays(rule.EndSpan);
        var d = DateOnly.FromDateTime(date);
        return d >= start && d <= end;
    }

    private static bool IsNear(DateTime date, DateTime target, int before, int after)
    {
        var d = DateOnly.FromDateTime(date);
        var t = DateOnly.FromDateTime(target);
        return d >= t.AddDays(-before) && d <= t.AddDays(after);
    }

    private static bool TryParse(string text, out DateTime date) =>
        DateTime.TryParseExact(text, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out date);
}
