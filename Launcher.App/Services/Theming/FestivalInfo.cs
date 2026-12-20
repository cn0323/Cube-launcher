/*
 * Cube Launcher
 * Copyright (C) 2026 重念
 * SPDX-License-Identifier: GPL-3.0-only
 */

namespace Launcher.App.Services;

/// <summary>
/// 当前节日的描述信息，用于节日菜单与主题叠加。
/// </summary>
public sealed class FestivalInfo
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Greeting { get; init; }
    public required string Emoji { get; init; }
    public required string AccentHex { get; init; }
    public required string ThemeSource { get; init; }
}
