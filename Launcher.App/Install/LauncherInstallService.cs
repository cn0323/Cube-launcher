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

using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Win32;

namespace Launcher.App.Install;

/// <summary>
/// 安装与卸载的实际动作。所有磁盘与注册表操作都在后台线程执行，
/// 界面只通过 <see cref="LauncherInstallProgress"/> 拿进度。
/// </summary>
public sealed class LauncherInstallService
{
    /// <summary>复制到安装目录的文件类型：程序本体、依赖库与运行时配置。</summary>
    private static readonly HashSet<string> PayloadExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe",
        ".dll",
        ".json",
    };

    public Task InstallAsync(
        LauncherInstallRequest request,
        IProgress<LauncherInstallProgress>? progress,
        CancellationToken cancellationToken = default)
        => Task.Run(() => Install(request, progress, cancellationToken), cancellationToken);

    /// <summary>执行卸载；返回值表示是否留下了「等待进程退出后自删」的脚本。</summary>
    public Task<bool> UninstallAsync(
        LauncherUninstallRequest request,
        IProgress<LauncherInstallProgress>? progress,
        CancellationToken cancellationToken = default)
        => Task.Run(() => Uninstall(request, progress, cancellationToken), cancellationToken);

    private static void Install(
        LauncherInstallRequest request,
        IProgress<LauncherInstallProgress>? progress,
        CancellationToken cancellationToken)
    {
        var targetDirectory = NormalizeInstallDirectory(request.InstallDirectory);
        var sourceDirectory = LauncherInstallLayout.CurrentDirectory;

        Report(progress, 0.02, 0, "正在准备安装目录…");
        Directory.CreateDirectory(targetDirectory);
        cancellationToken.ThrowIfCancellationRequested();

        var payload = CollectPayloadFiles(sourceDirectory, targetDirectory);
        var copied = 0;
        var total = Math.Max(1, payload.Count);

        foreach (var file in payload)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var destination = Path.Combine(targetDirectory, Path.GetRelativePath(sourceDirectory, file));
            var destinationFolder = Path.GetDirectoryName(destination);
            if (!string.IsNullOrEmpty(destinationFolder))
                Directory.CreateDirectory(destinationFolder);

            // 源文件就是目标文件时（在安装目录里再次运行安装程序）跳过复制，避免自己写自己。
            if (!string.Equals(Path.GetFullPath(file), Path.GetFullPath(destination), StringComparison.OrdinalIgnoreCase))
                CopyFile(file, destination);

            copied++;
            Report(progress, 0.05 + 0.62 * copied / total, 1, $"正在复制程序文件 {copied}/{total}");
        }

        cancellationToken.ThrowIfCancellationRequested();
        Report(progress, 0.72, 2, "正在登记卸载信息…");
        var executable = Path.Combine(targetDirectory, Path.GetFileName(LauncherInstallLayout.CurrentExecutablePath));
        WriteUninstallEntry(targetDirectory, executable, LauncherInstallLayout.GetDirectorySize(targetDirectory));

        cancellationToken.ThrowIfCancellationRequested();
        Report(progress, 0.86, 3, "正在创建快捷方式…");
        if (request.CreateDesktopShortcut)
            TryCreateShortcut(LauncherInstallLayout.DesktopShortcutPath, executable, targetDirectory);

        if (request.CreateStartMenuShortcut)
            TryCreateShortcut(LauncherInstallLayout.StartMenuShortcutPath, executable, targetDirectory);

        Report(progress, 1, 4, "安装完成");
    }

    private static bool Uninstall(
        LauncherUninstallRequest request,
        IProgress<LauncherInstallProgress>? progress,
        CancellationToken cancellationToken)
    {
        var installDirectory = NormalizeInstallDirectory(request.InstallDirectory);

        // 绿色版常见情形：程序从解压目录启动，注册表里登记的却是另一处。
        // 只按安装目录删，运行目录里的 .minecraft / CL 就会留下来，看起来就是「卸不干净」。
        var runningDirectory = Path.GetFullPath(LauncherInstallLayout.CurrentDirectory).TrimEnd('\\');
        var targets = new List<string> { installDirectory };
        if (!string.Equals(runningDirectory, installDirectory, StringComparison.OrdinalIgnoreCase) &&
            IsSafeDirectory(runningDirectory))
        {
            targets.Add(runningDirectory);
        }

        var runningFromTarget = string.Equals(
            runningDirectory,
            Path.GetFullPath(installDirectory).TrimEnd('\\'),
            StringComparison.OrdinalIgnoreCase);

        var failed = new List<string>();

        // 启动器允许把游戏目录指到别处，设置里记着哪个才是真正在用的。
        // 必须在删 CL 之前读，删完就没线索了。
        var configuredMinecraftDirectories = ResolveConfiguredMinecraftDirectories(targets);

        // 第 1 步：快捷方式
        Report(progress, 0.03, 0, "正在删除快捷方式…");
        DeleteOrTrack(LauncherInstallLayout.DesktopShortcutPath, failed);
        DeleteOrTrack(LauncherInstallLayout.StartMenuShortcutPath, failed);
        DeleteOrTrack(LauncherInstallLayout.StartMenuFolderPath, failed);
        cancellationToken.ThrowIfCancellationRequested();

        // 第 2 步：CL（设置、缓存、日志）与账号令牌
        if (request.RemoveUserData)
        {
            Report(progress, 0.16, 1, "正在删除 CL 文件夹…");
            foreach (var target in targets)
                DeleteOrTrack(LauncherInstallLayout.ResolveStorageDirectory(target), failed);

            DeleteOrTrack(LauncherInstallLayout.AccountDataDirectory, failed);
        }
        else
        {
            Report(progress, 0.16, 1, "已保留 CL 文件夹");
        }

        cancellationToken.ThrowIfCancellationRequested();

        // 第 3 步：.minecraft（实例、存档、Mod、资源包）
        if (request.RemoveMinecraftData)
        {
            Report(progress, 0.32, 2, "正在删除 .minecraft 文件夹…");
            foreach (var target in targets)
                DeleteOrTrack(LauncherInstallLayout.ResolveMinecraftDirectory(target), failed);

            foreach (var directory in configuredMinecraftDirectories)
                DeleteOrTrack(directory, failed);
        }
        else
        {
            Report(progress, 0.32, 2, "已保留 .minecraft 文件夹");
        }

        cancellationToken.ThrowIfCancellationRequested();

        // 第 4 步：卸载信息 + 程序文件
        Report(progress, 0.46, 3, "正在移除卸载信息…");
        TryDeleteUninstallEntry();

        Report(progress, 0.54, 3, "正在删除程序文件…");

        var executableName = Path.GetFileName(LauncherInstallLayout.CurrentExecutablePath);

        // 没勾选的目录必须留着，清空时跳过。
        var keepDirectories = new List<string>();
        if (!request.RemoveUserData)
        {
            foreach (var target in targets)
                keepDirectories.Add(LauncherInstallLayout.ResolveStorageDirectory(target));
        }

        if (!request.RemoveMinecraftData)
        {
            foreach (var target in targets)
                keepDirectories.Add(LauncherInstallLayout.ResolveMinecraftDirectory(target));
        }

        foreach (var target in targets)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!Directory.Exists(target))
                continue;

            var isRunningHere = string.Equals(
                Path.GetFullPath(LauncherInstallLayout.CurrentDirectory).TrimEnd('\\'),
                Path.GetFullPath(target).TrimEnd('\\'),
                StringComparison.OrdinalIgnoreCase);

            // 当前进程就在这个目录里时，exe 本身删不掉，留给延迟脚本。
            var keepFile = isRunningHere ? Path.Combine(target, executableName) : null;
            DeleteDirectoryContentExcept(target, keepFile, keepDirectories, failed);

            // 目录清空后顺手删掉；非运行目录清空即删，运行目录留给延迟脚本。
            if (!isRunningHere)
                DeleteOrTrack(target, failed);
        }

        Report(progress, 0.86, 3, "正在收尾…");

        var needsSelfDelete = runningFromTarget && File.Exists(Path.Combine(installDirectory, executableName));

        // 有残留（被 Java 或日志占用之类）就生成清理脚本，等进程退出后补刀。
        if (needsSelfDelete || failed.Count > 0)
        {
            ScheduleCleanup(installDirectory, targets, failed, needsSelfDelete);
        }

        Report(progress, 1, 4, failed.Count == 0
            ? "卸载完成"
            : $"卸载完成，{failed.Count} 项被占用，退出后自动清理");

        LastFailureCount = failed.Count;
        return needsSelfDelete;
    }

    /// <summary>上一次卸载没能立刻删掉的项数，界面用来决定完成页的措辞。</summary>
    public static int LastFailureCount { get; private set; }

    /// <summary>
    /// 生成延迟清理脚本：等当前进程退出后删掉 exe、残留目录，最后自删。
    /// </summary>
    public static void ScheduleCleanup(
        string installDirectory,
        IEnumerable<string> targetDirectories,
        IEnumerable<string> failedPaths,
        bool deleteSelf)
    {
        try
        {
            var executable = Path.Combine(installDirectory, Path.GetFileName(LauncherInstallLayout.CurrentExecutablePath));
            var directories = targetDirectories
                .Concat(failedPaths)
                .Where(IsSafeDirectory)
                .Select(path => path.TrimEnd('\\'))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var scriptPath = Path.Combine(Path.GetTempPath(), $"cubelauncher-uninstall-{Guid.NewGuid():N}.cmd");
            var lines = new List<string>
            {
                "@echo off",
                "setlocal",
            };

            if (deleteSelf)
            {
                // 最多等 30 秒，避免 exe 一直删不掉时脚本永远挂着。
                lines.Add("for /l %%i in (1,1,30) do (");
                lines.Add($"  if exist \"{executable}\" timeout /t 1 /nobreak >nul 2>nul");
                lines.Add(")");
                lines.Add($"del /f /q \"{executable}\" >nul 2>nul");
            }

            foreach (var directory in directories)
            {
                // 目录可能还压着 java 写的日志，多试几次。
                lines.Add($"for /l %%i in (1,1,3) do (");
                lines.Add($"  if exist \"{directory}\" timeout /t 1 /nobreak >nul 2>nul");
                lines.Add($"  if exist \"{directory}\" rmdir /s /q \"{directory}\" >nul 2>nul");
                lines.Add(")");
            }

            lines.Add("del /f /q \"%~f0\" >nul 2>nul");

            File.WriteAllText(scriptPath, string.Join(Environment.NewLine, lines));

            Process.Start(new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c \"\"{scriptPath}\"\"",
                CreateNoWindow = true,
                UseShellExecute = false,
                WindowStyle = ProcessWindowStyle.Hidden,
            });
        }
        catch
        {
            // 脚本没起来就留下目录，用户下次可以手动删，不影响卸载已完成的结论。
        }
    }

    /// <summary>兼容旧调用点：只删自身。</summary>
    public static void ScheduleSelfDelete(string installDirectory)
        => ScheduleCleanup(installDirectory, [installDirectory], [], deleteSelf: true);

    private static List<string> CollectPayloadFiles(string sourceDirectory, string targetDirectory)
    {
        var files = new List<string>();
        var target = Path.GetFullPath(targetDirectory);
        var source = Path.GetFullPath(sourceDirectory);

        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            if (!PayloadExtensions.Contains(Path.GetExtension(file)))
                continue;

            var relative = Path.GetRelativePath(source, file);
            if (relative.StartsWith("..", StringComparison.Ordinal))
                continue;

            // CL 和 .minecraft 是数据与游戏目录，不跟着安装走。
            // 否则整个 .minecraft 里的 json（版本清单、整合包配置）会被当成程序文件复制进去。
            if (IsUnderDirectory(relative, LauncherInstallLayout.StorageDirectoryName) ||
                IsUnderDirectory(relative, LauncherInstallLayout.MinecraftDirectoryName))
            {
                continue;
            }

            // 目标目录在源目录里面时，别把已经装好的文件再复制一遍。
            if (Path.GetFullPath(file).StartsWith(target + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                continue;

            files.Add(file);
        }

        return files;
    }

    private static bool IsUnderDirectory(string relativePath, string directoryName)
    {
        var prefix = directoryName + Path.DirectorySeparatorChar;
        return relativePath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(relativePath.TrimEnd(Path.DirectorySeparatorChar), directoryName, StringComparison.OrdinalIgnoreCase);
    }

    private static void CopyFile(string source, string destination)
    {
        try
        {
            File.Copy(source, destination, overwrite: true);
        }
        catch (IOException)
        {
            // 目标正在被占用（例如安装目录里的旧版本还开着）时，先写临时文件再替换一次。
            var staging = destination + ".new";
            File.Copy(source, staging, overwrite: true);
            try
            {
                File.Move(staging, destination, overwrite: true);
            }
            catch (IOException)
            {
                // 仍然替换不了就保留临时文件，下次启动会覆盖。
            }
        }
    }

    private static void WriteUninstallEntry(string installDirectory, string executable, long sizeBytes)
    {
        using var key = Registry.CurrentUser.CreateSubKey(LauncherInstallLayout.RegistryKeyPath);
        if (key is null)
            return;

        var version = typeof(LauncherInstallService).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? typeof(LauncherInstallService).Assembly.GetName().Version?.ToString(3)
            ?? "1.0.0";

        // InformationalVersion 可能带 +commit 后缀，注册表里只留版本号。
        var separator = version.IndexOf('+');
        if (separator > 0)
            version = version[..separator];

        key.SetValue("DisplayName", LauncherInstallLayout.ProductName, RegistryValueKind.String);
        key.SetValue("DisplayVersion", version, RegistryValueKind.String);
        key.SetValue("Publisher", "重念", RegistryValueKind.String);
        key.SetValue("InstallLocation", installDirectory, RegistryValueKind.String);
        key.SetValue("DisplayIcon", executable, RegistryValueKind.String);
        key.SetValue("UninstallString", $"\"{executable}\" --uninstall", RegistryValueKind.String);
        key.SetValue("QuietUninstallString", $"\"{executable}\" --uninstall --quiet", RegistryValueKind.String);
        key.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"), RegistryValueKind.String);
        key.SetValue("EstimatedSize", (int)Math.Max(1, sizeBytes / 1024), RegistryValueKind.DWord);
        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
    }

    private static void TryDeleteUninstallEntry()
    {
        try
        {
            Registry.CurrentUser.DeleteSubKeyTree(LauncherInstallLayout.RegistryKeyPath, throwOnMissingSubKey: false);
        }
        catch
        {
            // 注册表被策略锁住时忽略，其余清理照常进行。
        }
    }

    /// <summary>
    /// 通过 WScript.Shell 生成 .lnk。
    /// 这里走反射而不是 dynamic：单文件发布下动态绑定器偶尔会抛异常，
    /// 一旦抛了快捷方式就静默失败，开始菜单里看不到应用，很难排查。
    /// </summary>
    private static void TryCreateShortcut(string shortcutPath, string executable, string workingDirectory)
    {
        object? shell = null;
        object? shortcut = null;
        try
        {
            var shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType is null)
                return;

            shell = Activator.CreateInstance(shellType);
            if (shell is null)
                return;

            shortcut = shellType.InvokeMember(
                "CreateShortcut",
                BindingFlags.InvokeMethod,
                binder: null,
                target: shell,
                args: [shortcutPath]);
            if (shortcut is null)
                return;

            var shortcutType = shortcut.GetType();
            shortcutType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, [executable]);
            shortcutType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, [workingDirectory]);
            shortcutType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, [executable]);
            shortcutType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, [LauncherInstallLayout.ProductName]);
            shortcutType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
        }
        catch
        {
            // 快捷方式失败不影响安装本身，开始菜单和桌面少了图标而已。
        }
        finally
        {
            if (shortcut is not null && Marshal.IsComObject(shortcut))
                Marshal.FinalReleaseComObject(shortcut);

            if (shell is not null && Marshal.IsComObject(shell))
                Marshal.FinalReleaseComObject(shell);
        }
    }

    /// <summary>从各安装位置下的 CL\settings.json 读出用户实际在用的游戏目录。</summary>
    private static List<string> ResolveConfiguredMinecraftDirectories(IEnumerable<string> targets)
    {
        var result = new List<string>();

        foreach (var target in targets)
        {
            var settingsPath = Path.Combine(
                LauncherInstallLayout.ResolveStorageDirectory(target),
                "settings.json");

            try
            {
                if (!File.Exists(settingsPath))
                    continue;

                using var document = JsonDocument.Parse(File.ReadAllText(settingsPath));
                if (!document.RootElement.TryGetProperty("MinecraftDirectory", out var element) ||
                    element.ValueKind != JsonValueKind.String)
                {
                    continue;
                }

                var value = element.GetString();
                if (string.IsNullOrWhiteSpace(value))
                    continue;

                var full = Path.GetFullPath(value).TrimEnd('\\');
                if (Directory.Exists(full) && IsSafeDirectory(full))
                    result.Add(full);
            }
            catch
            {
                // 设置文件读不了就只删默认位置，不影响其余流程。
            }
        }

        return result
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// 清空目录内容：保留指定文件（正在运行的 exe）和指定子目录（用户选择保留的数据）。
    /// </summary>
    private static void DeleteDirectoryContentExcept(
        string directory,
        string? keepFile,
        IReadOnlyCollection<string> keepDirectories,
        List<string> failed)
    {
        try
        {
            foreach (var file in Directory.EnumerateFiles(directory))
            {
                if (keepFile is not null && string.Equals(file, keepFile, StringComparison.OrdinalIgnoreCase))
                    continue;

                DeleteOrTrack(file, failed);
            }

            foreach (var subDirectory in Directory.EnumerateDirectories(directory))
            {
                if (keepDirectories.Any(keep =>
                        string.Equals(
                            Path.GetFullPath(keep).TrimEnd('\\'),
                            Path.GetFullPath(subDirectory).TrimEnd('\\'),
                            StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                DeleteOrTrack(subDirectory, failed);
            }
        }
        catch
        {
            // 目录遍历失败时留给延迟脚本处理。
        }
    }

    /// <summary>删除文件或目录，删完还在的记进失败清单。</summary>
    private static void DeleteOrTrack(string path, List<string> failed)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
                return;
            }

            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // 占用、只读、权限不足都归到残留，稍后由脚本再试。
        }

        if (Directory.Exists(path) || File.Exists(path))
            failed.Add(path);
    }

    private static void TryDeleteDirectory(string directory)
    {
        try
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
        catch
        {
            // 占用中的目录留在原地，不把卸载卡死。
        }
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // 同上。
        }
    }

    /// <summary>
    /// 挡住危险目标：磁盘根目录、用户主目录、桌面、文档、AppData 这些位置绝不能整目录清空。
    /// 绿色版被人随手放在桌面时尤其要紧。
    /// </summary>
    private static bool IsSafeDirectory(string path)
    {
        try
        {
            var full = Path.GetFullPath(path).TrimEnd('\\');
            var root = Path.GetPathRoot(full)?.TrimEnd('\\');
            if (string.IsNullOrEmpty(full) || full.Length <= 3)
                return false;

            if (!string.IsNullOrEmpty(root) && string.Equals(full, root, StringComparison.OrdinalIgnoreCase))
                return false;

            var protectedPaths = new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
                Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
                Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                Environment.GetFolderPath(Environment.SpecialFolder.System),
            };

            foreach (var candidate in protectedPaths)
            {
                if (string.IsNullOrWhiteSpace(candidate))
                    continue;

                if (string.Equals(full, Path.GetFullPath(candidate).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                    return false;
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string NormalizeInstallDirectory(string raw)
    {
        var value = string.IsNullOrWhiteSpace(raw) ? LauncherInstallLayout.DefaultInstallDirectory : raw.Trim();
        value = value.Trim('"').Trim();

        var full = Path.GetFullPath(value);
        var root = Path.GetPathRoot(full);
        if (string.IsNullOrEmpty(root) || string.Equals(full.TrimEnd('\\'), root.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("安装位置不能是磁盘根目录。");

        return full.TrimEnd('\\');
    }

    private static void Report(IProgress<LauncherInstallProgress>? progress, double fraction, int step, string stage)
        => progress?.Report(new LauncherInstallProgress(Math.Clamp(fraction, 0, 1), step, stage));
}
