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

using System.IO;

namespace Launcher.App.Install;

/// <summary>
/// 安装相关的固定位置：安装目录、数据目录、注册表卸载项。
/// 全部落在当前用户下，避免安装和卸载都需要管理员权限。
/// </summary>
public static class LauncherInstallLayout
{
    public const string ProductName = "Cube Launcher";

    public const string RegistryKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\CubeLauncher";

    public const string ShortcutFileName = "Cube Launcher.lnk";

    /// <summary>启动器自己的设置 / 缓存 / 日志 / 实例清单目录名。</summary>
    public const string StorageDirectoryName = "CL";

    /// <summary>游戏目录名，和官方启动器保持一致。</summary>
    public const string MinecraftDirectoryName = ".minecraft";

    public static string DefaultInstallDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Programs",
        "CubeLauncher");

    /// <summary>设置、缓存、日志所在目录，卸载时按需清理。</summary>
    public static string DataDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CubeLauncher");

    /// <summary>某个目录下的 CL 子目录。</summary>
    public static string ResolveStorageDirectory(string baseDirectory) =>
        Path.Combine(baseDirectory, StorageDirectoryName);

    /// <summary>某个目录下的 .minecraft 子目录。</summary>
    public static string ResolveMinecraftDirectory(string baseDirectory) =>
        Path.Combine(baseDirectory, MinecraftDirectoryName);

    /// <summary>账号令牌放在 %APPDATA%\CL\accounts，和游戏目录分开。</summary>
    public static string AccountDataDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        StorageDirectoryName);

    /// <summary>开始菜单里可能存在的分组目录（老版本装过的话会留下）。</summary>
    public static string StartMenuFolderPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Programs),
        ProductName);

    public static string CurrentExecutablePath =>
        Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "CubeLauncher_x64.exe");

    public static string CurrentDirectory =>
        Path.GetDirectoryName(CurrentExecutablePath) ?? AppContext.BaseDirectory;

    /// <summary>已安装目录；没有登记过卸载项时返回 null。</summary>
    public static string? InstalledDirectory
    {
        get
        {
            try
            {
                using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RegistryKeyPath);
                var location = key?.GetValue("InstallLocation") as string;
                return string.IsNullOrWhiteSpace(location) ? null : location;
            }
            catch
            {
                return null;
            }
        }
    }

    /// <summary>当前进程是否就跑在安装目录里。</summary>
    public static bool IsRunningFromInstallDirectory
    {
        get
        {
            var installed = InstalledDirectory;
            if (string.IsNullOrWhiteSpace(installed))
                return false;

            return string.Equals(
                TrimSeparator(Path.GetFullPath(installed)),
                TrimSeparator(Path.GetFullPath(CurrentDirectory)),
                StringComparison.OrdinalIgnoreCase);
        }
    }

    public static long GetDirectorySize(string directory)
    {
        try
        {
            if (!Directory.Exists(directory))
                return 0;

            long total = 0;
            foreach (var file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
            {
                try
                {
                    total += new FileInfo(file).Length;
                }
                catch
                {
                    // 单个文件读不到就跳过，不打断整体统计。
                }
            }

            return total;
        }
        catch
        {
            return 0;
        }
    }

    public static string FormatSize(long bytes)
    {
        if (bytes <= 0)
            return "0 MB";

        double megabytes = bytes / 1024d / 1024d;
        return megabytes >= 1024
            ? $"{megabytes / 1024:0.##} GB"
            : $"{Math.Max(1, Math.Round(megabytes)):0} MB";
    }

    public static string DesktopShortcutPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
        ShortcutFileName);

    public static string StartMenuShortcutPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Programs),
        ShortcutFileName);

    private static string TrimSeparator(string path) =>
        path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
}
