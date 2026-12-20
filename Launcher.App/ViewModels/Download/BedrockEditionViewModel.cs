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

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Launcher.App.Resources;
using Launcher.App.Services;

namespace Launcher.App.ViewModels.Download;

/// <summary>
/// 基岩版 / Rust 版下载引导页：列出 Horizon、Cinnabar 与官方基岩版三个来源，
/// 只负责展示信息并用系统浏览器打开官网 / 下载页，不内置运行这些客户端。
/// </summary>
public sealed partial class BedrockEditionViewModel : ObservableObject
{
    private readonly IExternalLinkService externalLinkService;
    private readonly IFloatingMessageService floatingMessageService;

    public BedrockEditionViewModel(
        IExternalLinkService externalLinkService,
        IFloatingMessageService floatingMessageService)
    {
        this.externalLinkService = externalLinkService;
        this.floatingMessageService = floatingMessageService;
        Sources.Add(CreateHorizon());
        Sources.Add(CreateCinnabar());
        Sources.Add(CreateOfficialBedrock());
    }

    [ObservableProperty]
    private BedrockEditionItem? selectedSource;

    public System.Collections.ObjectModel.ObservableCollection<BedrockEditionItem> Sources { get; } = [];

    public string SectionTitle => Strings.Download_BedrockSectionTitle;

    public string SectionDescription => Strings.Download_BedrockSectionDescription;

    public string NoticeText => Strings.Download_BedrockNotice;

    public string OpenOfficialText => Strings.Download_BedrockOpenOfficial;

    public string OpenDownloadText => Strings.Download_BedrockOpenDownload;

    [RelayCommand]
    private void OpenOfficial(BedrockEditionItem item) => TryOpen(item.OfficialUrl);

    [RelayCommand]
    private void OpenDownload(BedrockEditionItem item) => TryOpen(item.DownloadUrl);

    private void TryOpen(string url)
    {
        if (!externalLinkService.TryOpen(url))
            floatingMessageService.Show(Strings.Status_OpenExternalLinkFailed);
    }

    private static BedrockEditionItem CreateHorizon() => new()
    {
        Id = "horizon",
        Name = "Horizon",
        Edition = "Java 26.3 · Rust",
        Badge = "Rust",
        Description = Strings.Download_BedrockHorizonDesc,
        Platforms = "Windows · macOS · Linux",
        Requires = Strings.Download_BedrockRequiresJava,
        Accent = "#F97316",
        OfficialUrl = "https://playhorizon.dev/",
        DownloadUrl = "https://playhorizon.dev/releases",
        IconKey = "instance_download_page/release"
    };

    private static BedrockEditionItem CreateCinnabar() => new()
    {
        Id = "cinnabar",
        Name = "Cinnabar",
        Edition = "Bedrock · Rust",
        Badge = "Rust",
        Description = Strings.Download_BedrockCinnabarDesc,
        Platforms = "Windows · macOS · Linux",
        Requires = Strings.Download_BedrockRequiresBedrock,
        Accent = "#EC4899",
        OfficialUrl = "https://github.com/cinnabar-mc/cinnabar",
        DownloadUrl = "https://github.com/cinnabar-mc/cinnabar/releases",
        IconKey = "instance_download_page/snapshot"
    };

    private static BedrockEditionItem CreateOfficialBedrock() => new()
    {
        Id = "bedrock",
        Name = "Minecraft Bedrock",
        Edition = "官方基岩版 · C++",
        Badge = "官方",
        Description = Strings.Download_BedrockOfficialDesc,
        Platforms = "Windows · 主机 · 移动端",
        Requires = Strings.Download_BedrockRequiresAccount,
        Accent = "#22C55E",
        OfficialUrl = "https://www.minecraft.net/zh-hans/download",
        DownloadUrl = "https://www.microsoft.com/zh-cn/p/minecraft-for-windows/9nblggh2jhnp",
        IconKey = "instance_download_page/localimport"
    };
}
