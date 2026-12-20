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

namespace Launcher.App.ViewModels.Download;

/// <summary>
/// 基岩版 / Rust 版 Minecraft 的一个可下载来源。
/// 这些是第三方或官方客户端，启动器本身不内置运行，只做引导下载与官网跳转。
/// </summary>
public sealed class BedrockEditionItem
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Edition { get; init; }
    public required string Badge { get; init; }
    public required string Description { get; init; }
    public required string Platforms { get; init; }
    public required string Requires { get; init; }
    public required string Accent { get; init; }
    public required string OfficialUrl { get; init; }
    public required string DownloadUrl { get; init; }
    public string? IconKey { get; init; }
}
