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

public enum LauncherShellMode
{
    Normal,
    Install,
    Uninstall,
}

/// <summary>
/// 同一个可执行文件兼作安装程序与卸载程序：
/// <c>CubeLauncher_x64.exe --setup</c> 进安装向导，<c>--uninstall</c> 进卸载向导。
/// 文件名里带 setup 时也直接进安装向导，方便单独放一个安装包。
/// </summary>
public static class LauncherShellCommandLine
{
    public static LauncherShellMode Parse(IReadOnlyList<string> args)
    {
        foreach (var argument in args)
        {
            var value = argument.Trim().TrimStart('-', '/').ToLowerInvariant();
            switch (value)
            {
                case "install":
                case "setup":
                    return LauncherShellMode.Install;
                case "uninstall":
                case "remove":
                    return LauncherShellMode.Uninstall;
            }
        }

        var executableName = Path.GetFileNameWithoutExtension(LauncherInstallLayout.CurrentExecutablePath);
        if (executableName.Contains("setup", StringComparison.OrdinalIgnoreCase)
            || executableName.Contains("installer", StringComparison.OrdinalIgnoreCase))
        {
            return LauncherShellMode.Install;
        }

        return LauncherShellMode.Normal;
    }

    public static bool IsQuiet(IReadOnlyList<string> args)
        => args.Any(argument => string.Equals(
            argument.Trim().TrimStart('-', '/'),
            "quiet",
            StringComparison.OrdinalIgnoreCase));
}
