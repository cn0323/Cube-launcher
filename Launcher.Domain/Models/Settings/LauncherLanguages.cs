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

namespace Launcher.Domain.Models;

public static class LauncherLanguages
{
    public const string SimplifiedChinese = "zh-Hans";
    public const string TraditionalChinese = "zh-Hant";
    public const string Japanese = "ja-JP";
    public const string English = "en";

    public static bool IsChineseCulture(CultureInfo culture) =>
        string.Equals(culture.TwoLetterISOLanguageName, "zh", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// 把任意写法（<c>ja</c>、<c>ja-JP</c>、<c>en-US</c>、<c>zh-TW</c> 等）收敛到四个受支持的标识。
    /// 只做精确匹配会让 <c>ja</c> 这类短标识掉回默认语言，向导里选日语就变成没反应。
    /// </summary>
    public static string Normalize(string? language)
    {
        if (string.IsNullOrWhiteSpace(language))
            return LauncherDefaults.DefaultLauncherLanguage;

        var value = language.Trim();
        if (string.Equals(value, English, StringComparison.OrdinalIgnoreCase))
            return English;

        if (string.Equals(value, TraditionalChinese, StringComparison.OrdinalIgnoreCase))
            return TraditionalChinese;

        if (string.Equals(value, Japanese, StringComparison.OrdinalIgnoreCase))
            return Japanese;

        if (string.Equals(value, SimplifiedChinese, StringComparison.OrdinalIgnoreCase))
            return SimplifiedChinese;

        CultureInfo culture;
        try
        {
            culture = CultureInfo.GetCultureInfo(value);
        }
        catch (CultureNotFoundException)
        {
            return LauncherDefaults.DefaultLauncherLanguage;
        }

        return culture.TwoLetterISOLanguageName.ToLowerInvariant() switch
        {
            "zh" => IsTraditionalChinese(culture) ? TraditionalChinese : SimplifiedChinese,
            "ja" => Japanese,
            "en" => English,
            _ => LauncherDefaults.DefaultLauncherLanguage,
        };
    }

    private static bool IsTraditionalChinese(CultureInfo culture)
    {
        if (culture.Name.Contains("Hant", StringComparison.OrdinalIgnoreCase))
            return true;

        if (culture.Name.Contains("Hans", StringComparison.OrdinalIgnoreCase))
            return false;

        // 没有显式 script 时按地区判断：台湾、香港、澳门默认繁体。
        return culture.Name.EndsWith("-TW", StringComparison.OrdinalIgnoreCase)
            || culture.Name.EndsWith("-HK", StringComparison.OrdinalIgnoreCase)
            || culture.Name.EndsWith("-MO", StringComparison.OrdinalIgnoreCase);
    }
}
