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

namespace Launcher.App.Install;

/// <summary>安装选项。</summary>
public sealed record LauncherInstallRequest(
    string InstallDirectory,
    bool CreateDesktopShortcut,
    bool CreateStartMenuShortcut,
    bool LaunchAfterInstall);

/// <summary>卸载选项。</summary>
/// <param name="InstallDirectory">要删除的安装目录。</param>
/// <param name="RemoveUserData">是否连 CL（设置、缓存、日志）和账号一起删。</param>
/// <param name="RemoveMinecraftData">是否连 .minecraft（实例、存档、Mod、资源包）一起删。</param>
public sealed record LauncherUninstallRequest(
    string InstallDirectory,
    bool RemoveUserData,
    bool RemoveMinecraftData);

/// <summary>安装/卸载进度：0~1 的比例、当前做的事情、对应的步骤序号。</summary>
public sealed record LauncherInstallProgress(double Fraction, int StepIndex, string Stage);
