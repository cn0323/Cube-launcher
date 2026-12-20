using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CubeLauncher.Linux;

/// <summary>
/// Linux 端的 Minecraft 安装与启动核心：读取官方清单、下载版本文件、解压原生库并离线启动。
/// </summary>
public sealed class MinecraftService
{
    private static readonly HttpClient Http = CreateHttpClient();
    private static List<VersionEntry>? cachedVersions;

    public static string LauncherVersion => "1.3.8";

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient(new SocketsHttpHandler
        {
            AutomaticDecompression = System.Net.DecompressionMethods.All,
            ConnectTimeout = TimeSpan.FromSeconds(20)
        })
        {
            Timeout = TimeSpan.FromMinutes(10)
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("CubeLauncher-Linux/1.3.8");
        return client;
    }

    public static string CreateOfflineUuid(string name)
    {
        var hash = MD5.HashData(Encoding.UTF8.GetBytes("OfflinePlayer:" + name));
        hash[6] = (byte)((hash[6] & 0x0F) | 0x30);
        hash[8] = (byte)((hash[8] & 0x3F) | 0x80);
        var hex = Convert.ToHexString(hash).ToLowerInvariant();
        return $"{hex[..8]}-{hex[8..12]}-{hex[12..16]}-{hex[16..20]}-{hex[20..32]}";
    }

    public async Task<IReadOnlyList<VersionEntry>> GetVersionsAsync(bool forceRefresh = false, CancellationToken ct = default)
    {
        if (!forceRefresh && cachedVersions is { Count: > 0 })
            return cachedVersions;

        const string manifestUrl = "https://piston-meta.mojang.com/mc/game/version_manifest_v2.json";
        await using var stream = await Http.GetStreamAsync(manifestUrl, ct).ConfigureAwait(false);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct).ConfigureAwait(false);
        var list = new List<VersionEntry>();
        if (doc.RootElement.TryGetProperty("versions", out var versions))
        {
            foreach (var item in versions.EnumerateArray())
            {
                var id = item.TryGetProperty("id", out var idEl) ? idEl.GetString() ?? string.Empty : string.Empty;
                if (id.Length == 0) continue;
                list.Add(new VersionEntry
                {
                    Id = id,
                    Type = item.TryGetProperty("type", out var typeEl) ? typeEl.GetString() ?? string.Empty : string.Empty,
                    Url = item.TryGetProperty("url", out var urlEl) ? urlEl.GetString() ?? string.Empty : string.Empty,
                    ReleaseTime = item.TryGetProperty("releaseTime", out var timeEl) ? timeEl.GetString() ?? string.Empty : string.Empty
                });
            }
        }
        cachedVersions = list;
        return list;
    }

    public string? ResolveJava(string configuredPath)
    {
        if (!string.IsNullOrWhiteSpace(configuredPath))
        {
            var expanded = configuredPath.Trim();
            if (expanded.StartsWith('~'))
                expanded = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), expanded.TrimStart('~', '/'));
            if (File.Exists(expanded))
                return expanded;
        }

        var javaHome = Environment.GetEnvironmentVariable("JAVA_HOME");
        if (!string.IsNullOrWhiteSpace(javaHome))
        {
            var candidate = Path.Combine(javaHome, "bin", "java");
            if (File.Exists(candidate))
                return candidate;
        }

        var pathVar = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        foreach (var directory in pathVar.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                var candidate = Path.Combine(directory, "java");
                if (File.Exists(candidate))
                    return candidate;
            }
            catch
            {
                // 忽略 PATH 里的非法目录
            }
        }

        var jvmRoot = "/usr/lib/jvm";
        if (Directory.Exists(jvmRoot))
        {
            foreach (var directory in Directory.GetDirectories(jvmRoot).OrderByDescending(d => d))
            {
                var candidate = Path.Combine(directory, "bin", "java");
                if (File.Exists(candidate))
                    return candidate;
            }
        }

        return null;
    }

    public async Task<string> DescribeJavaAsync(string? javaPath, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(javaPath) || !File.Exists(javaPath))
            return "未检测到 Java";

        try
        {
            var psi = new ProcessStartInfo(javaPath)
            {
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                UseShellExecute = false
            };
            psi.ArgumentList.Add("-version");
            using var process = Process.Start(psi);
            if (process is null)
                return "无法启动 Java";

            var stderr = await process.StandardError.ReadToEndAsync(ct).ConfigureAwait(false);
            var stdout = await process.StandardOutput.ReadToEndAsync(ct).ConfigureAwait(false);
            await process.WaitForExitAsync(ct).ConfigureAwait(false);
            var text = (stderr + "\n" + stdout).Split('\n', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim();
            if (string.IsNullOrWhiteSpace(text))
                return "Java 已找到";
            return text.Length > 64 ? text[..64] : text;
        }
        catch (Exception ex)
        {
            return "Java 检测失败：" + ex.Message;
        }
    }

    public async Task InstallAsync(
        VersionEntry version,
        LauncherSettings settings,
        IProgress<ProgressInfo> progress,
        CancellationToken ct = default)
    {
        var root = settings.MinecraftDir;
        var versionDir = Path.Combine(root, "versions", version.Id);
        var librariesDir = Path.Combine(root, "libraries");
        var assetsDir = Path.Combine(root, "assets");
        Directory.CreateDirectory(versionDir);
        Directory.CreateDirectory(librariesDir);
        Directory.CreateDirectory(Path.Combine(assetsDir, "indexes"));
        Directory.CreateDirectory(Path.Combine(assetsDir, "objects"));

        progress.Report(new ProgressInfo($"读取 {version.Id} 版本信息…", 2));
        var detailPath = Path.Combine(versionDir, version.Id + ".json");
        if (!File.Exists(detailPath) || new FileInfo(detailPath).Length == 0)
            await DownloadFileAsync(version.Url, detailPath, null, progress, "版本信息", 2, 6, ct).ConfigureAwait(false);

        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(detailPath, ct).ConfigureAwait(false));
        var rootElement = doc.RootElement;

        // 客户端 jar
        progress.Report(new ProgressInfo($"下载客户端 {version.Id}.jar…", 6));
        var clientJar = Path.Combine(versionDir, version.Id + ".jar");
        if (rootElement.TryGetProperty("downloads", out var downloads)
            && downloads.TryGetProperty("client", out var client)
            && client.TryGetProperty("url", out var clientUrl)
            && clientUrl.GetString() is { Length: > 0 } clientUrlText
            && (!File.Exists(clientJar) || client.TryGetProperty("size", out var sizeEl) && new FileInfo(clientJar).Length != sizeEl.GetInt64()))
        {
            var sha1 = client.TryGetProperty("sha1", out var shaEl) ? shaEl.GetString() : null;
            await DownloadFileAsync(clientUrlText, clientJar, sha1, progress, "客户端", 6, 24, ct).ConfigureAwait(false);
        }

        // 依赖库
        var libraryJobs = CollectLibraryDownloads(rootElement, librariesDir);
        var totalLibs = Math.Max(1, libraryJobs.Count);
        var doneLibs = 0;
        progress.Report(new ProgressInfo($"下载依赖库（{libraryJobs.Count} 个）…", 24));
        foreach (var (url, path, sha1) in libraryJobs)
        {
            ct.ThrowIfCancellationRequested();
            if (!File.Exists(path))
                await DownloadFileAsync(url, path, sha1, progress, null, 0, 0, ct).ConfigureAwait(false);
            doneLibs++;
            if (doneLibs % 4 == 0 || doneLibs == totalLibs)
            {
                var pct = 24 + 24d * doneLibs / totalLibs;
                progress.Report(new ProgressInfo($"下载依赖库 {doneLibs}/{totalLibs}", pct));
            }
        }

        // 资源索引与对象
        progress.Report(new ProgressInfo("下载资源文件…", 48));
        if (rootElement.TryGetProperty("assetIndex", out var assetIndex))
        {
            var indexId = assetIndex.TryGetProperty("id", out var idEl) ? idEl.GetString() ?? "legacy" : "legacy";
            var indexUrl = assetIndex.TryGetProperty("url", out var indexUrlEl) ? indexUrlEl.GetString() : null;
            var indexSha = assetIndex.TryGetProperty("sha1", out var indexShaEl) ? indexShaEl.GetString() : null;
            var indexPath = Path.Combine(assetsDir, "indexes", indexId + ".json");
            if (!string.IsNullOrWhiteSpace(indexUrl) && (!File.Exists(indexPath) || new FileInfo(indexPath).Length == 0))
                await DownloadFileAsync(indexUrl, indexPath, indexSha, progress, null, 0, 0, ct).ConfigureAwait(false);

            if (File.Exists(indexPath))
            {
                using var indexDoc = JsonDocument.Parse(await File.ReadAllTextAsync(indexPath, ct).ConfigureAwait(false));
                if (indexDoc.RootElement.TryGetProperty("objects", out var objects))
                {
                    var pending = new List<(string Url, string Path)>();
                    foreach (var property in objects.EnumerateObject())
                    {
                        if (!property.Value.TryGetProperty("hash", out var hashEl))
                            continue;
                        var hash = hashEl.GetString();
                        if (string.IsNullOrWhiteSpace(hash) || hash.Length < 2)
                            continue;
                        var target = Path.Combine(assetsDir, "objects", hash[..2], hash);
                        if (!File.Exists(target) || new FileInfo(target).Length == 0)
                            pending.Add(($"https://resources.download.minecraft.net/{hash[..2]}/{hash}", target));
                    }

                    var total = Math.Max(1, pending.Count);
                    var done = 0;
                    progress.Report(new ProgressInfo($"下载资源文件 0/{pending.Count}", 50));
                    await Parallel.ForEachAsync(
                        pending,
                        new ParallelOptions { MaxDegreeOfParallelism = 24, CancellationToken = ct },
                        async (job, token) =>
                        {
                            await DownloadFileAsync(job.Url, job.Path, null, progress, null, 0, 0, token).ConfigureAwait(false);
                            var current = Interlocked.Increment(ref done);
                            if (current % 20 == 0 || current == total)
                            {
                                var pct = 50 + 44d * current / total;
                                progress.Report(new ProgressInfo($"下载资源文件 {current}/{pending.Count}", pct));
                            }
                        }).ConfigureAwait(false);
                }
            }
        }

        progress.Report(new ProgressInfo($"{version.Id} 已准备完成", 100));
    }

    public async Task<Process> LaunchAsync(
        VersionEntry version,
        LauncherSettings settings,
        IProgress<ProgressInfo> progress,
        Action<string>? onLog = null,
        CancellationToken ct = default)
    {
        var javaPath = ResolveJava(settings.JavaPath)
            ?? throw new InvalidOperationException("未找到 Java。请先在「设置」里填写 Java 路径，或安装 OpenJDK 17 / 21。");

        await InstallAsync(version, settings, progress, ct).ConfigureAwait(false);

        var root = settings.MinecraftDir;
        var versionDir = Path.Combine(root, "versions", version.Id);
        var detailPath = Path.Combine(versionDir, version.Id + ".json");
        var clientJar = Path.Combine(versionDir, version.Id + ".jar");
        if (!File.Exists(detailPath) || !File.Exists(clientJar))
            throw new InvalidOperationException($"版本 {version.Id} 的文件不完整，请先重新下载。");

        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(detailPath, ct).ConfigureAwait(false));
        var rootElement = doc.RootElement;
        var librariesDir = Path.Combine(root, "libraries");
        var nativesDir = Path.Combine(versionDir, "natives");
        var assetsDir = Path.Combine(root, "assets");
        var gameDir = Path.Combine(root, "instances", version.Id);
        Directory.CreateDirectory(gameDir);
        Directory.CreateDirectory(Path.Combine(root, "logs"));

        progress.Report(new ProgressInfo("解压原生库…", 100));
        ExtractNatives(rootElement, librariesDir, nativesDir);

        var classpath = BuildClasspath(rootElement, librariesDir, clientJar);
        var account = settings.Accounts.FirstOrDefault(a => string.Equals(a.Name, settings.SelectedAccount, StringComparison.Ordinal))
            ?? settings.Accounts.FirstOrDefault()
            ?? new AccountInfo { Name = "Player", Uuid = CreateOfflineUuid("Player") };
        var uuid = string.IsNullOrWhiteSpace(account.Uuid) ? CreateOfflineUuid(account.Name) : account.Uuid;
        var assetIndexId = rootElement.TryGetProperty("assetIndex", out var ai) && ai.TryGetProperty("id", out var aiId)
            ? aiId.GetString() ?? string.Empty
            : rootElement.TryGetProperty("assets", out var assetsEl) ? assetsEl.GetString() ?? string.Empty : string.Empty;
        var mainClass = rootElement.TryGetProperty("mainClass", out var mainEl) ? mainEl.GetString() ?? string.Empty : string.Empty;
        var versionType = rootElement.TryGetProperty("type", out var vtEl) ? vtEl.GetString() ?? "release" : "release";
        var memory = Math.Max(512, settings.MemoryMb);

        var replacements = new Dictionary<string, string>
        {
            ["natives_directory"] = nativesDir,
            ["launcher_name"] = "CubeLauncherLinux",
            ["launcher_version"] = LauncherVersion,
            ["classpath"] = classpath,
            ["classpath_separator"] = Path.PathSeparator.ToString(),
            ["library_directory"] = librariesDir,
            ["auth_player_name"] = account.Name,
            ["version_name"] = version.Id,
            ["game_directory"] = gameDir,
            ["assets_root"] = assetsDir,
            ["assets_index_name"] = assetIndexId,
            ["auth_uuid"] = uuid,
            ["auth_access_token"] = "0",
            ["auth_session"] = "0",
            ["clientid"] = "0",
            ["auth_xuid"] = "0",
            ["user_type"] = "legacy",
            ["version_type"] = versionType,
            ["resolution_width"] = settings.ResolutionWidth.ToString(),
            ["resolution_height"] = settings.ResolutionHeight.ToString(),
            ["user_properties"] = "{}"
        };

        var jvmArgs = new List<string>
        {
            $"-Xmx{memory}m",
            $"-Xms{Math.Min(memory, 1024)}m"
        };

        var addedFromJson = false;
        if (rootElement.TryGetProperty("arguments", out var arguments)
            && arguments.TryGetProperty("jvm", out var jvmArray))
        {
            foreach (var arg in ResolveArguments(jvmArray))
            {
                jvmArgs.Add(ReplacePlaceholders(arg, replacements));
                addedFromJson = true;
            }
        }

        if (!addedFromJson)
        {
            jvmArgs.Add($"-Djava.library.path={nativesDir}");
            jvmArgs.Add("-cp");
            jvmArgs.Add(classpath);
        }
        else
        {
            var joined = string.Join('\n', jvmArgs);
            if (!joined.Contains("-Djava.library.path=", StringComparison.Ordinal))
                jvmArgs.Add($"-Djava.library.path={nativesDir}");
            if (!jvmArgs.Contains("-cp") && !jvmArgs.Contains("--class-path") && !jvmArgs.Contains("-classpath"))
            {
                jvmArgs.Add("-cp");
                jvmArgs.Add(classpath);
            }
        }

        if (!string.IsNullOrWhiteSpace(mainClass))
            jvmArgs.Add(mainClass);

        var gameArgs = new List<string>();
        if (rootElement.TryGetProperty("arguments", out var gameArguments)
            && gameArguments.TryGetProperty("game", out var gameArray))
        {
            foreach (var arg in ResolveArguments(gameArray))
                gameArgs.Add(ReplacePlaceholders(arg, replacements));
        }
        else if (rootElement.TryGetProperty("minecraftArguments", out var legacyArgs)
                 && legacyArgs.GetString() is { Length: > 0 } legacyText)
        {
            foreach (var arg in legacyText.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                gameArgs.Add(ReplacePlaceholders(arg, replacements));
        }
        else
        {
            gameArgs.AddRange(
            [
                "--username", account.Name,
                "--version", version.Id,
                "--gameDir", gameDir,
                "--assetsDir", assetsDir,
                "--assetIndex", assetIndexId,
                "--uuid", uuid,
                "--accessToken", "0",
                "--userType", "legacy",
                "--versionType", versionType
            ]);
        }

        var logPath = Path.Combine(root, "logs", $"cube-linux-{version.Id}.log");
        var logWriter = TextWriter.Synchronized(new StreamWriter(logPath, append: false, Encoding.UTF8) { AutoFlush = true });
        logWriter.WriteLine($"[Cube Launcher Linux {LauncherVersion}] {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        logWriter.WriteLine($"Java: {javaPath}");
        logWriter.WriteLine($"Version: {version.Id}  Player: {account.Name}  Memory: {memory}MB");
        logWriter.WriteLine();

        var psi = new ProcessStartInfo
        {
            FileName = javaPath,
            WorkingDirectory = gameDir,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = false
        };
        foreach (var arg in jvmArgs) psi.ArgumentList.Add(arg);
        foreach (var arg in gameArgs) psi.ArgumentList.Add(arg);

        progress.Report(new ProgressInfo("正在启动 Minecraft…", 100));
        var process = new Process { StartInfo = psi, EnableRaisingEvents = true };
        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is null) return;
            lock (logWriter) logWriter.WriteLine(e.Data);
            onLog?.Invoke(e.Data);
        };
        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is null) return;
            lock (logWriter) logWriter.WriteLine("[stderr] " + e.Data);
            onLog?.Invoke(e.Data);
        };
        process.Exited += (_, _) =>
        {
            lock (logWriter)
            {
                logWriter.WriteLine($"[进程退出] code={process.ExitCode} {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                logWriter.Flush();
            }
        };

        if (!process.Start())
            throw new InvalidOperationException("无法启动 Java 进程。");
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        return process;
    }

    private static bool TryParseSha1(string sha1, out byte[] expected)
    {
        expected = [];
        if (string.IsNullOrWhiteSpace(sha1) || sha1.Length != 40)
            return false;
        try
        {
            expected = Convert.FromHexString(sha1);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static async Task DownloadFileAsync(
        string url,
        string destination,
        string? sha1,
        IProgress<ProgressInfo> progress,
        string? label,
        double stageStart,
        double stageEnd,
        CancellationToken ct)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        var temp = destination + ".part";

        using (var response = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false))
        {
            response.EnsureSuccessStatusCode();
            var total = response.Content.Headers.ContentLength ?? -1;
            await using var source = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
            await using var target = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
            var buffer = new byte[81920];
            long readTotal = 0;
            var lastReport = DateTime.UtcNow;
            int read;
            while ((read = await source.ReadAsync(buffer, ct).ConfigureAwait(false)) > 0)
            {
                await target.WriteAsync(buffer.AsMemory(0, read), ct).ConfigureAwait(false);
                readTotal += read;
                if (label is not null && total > 0 && DateTime.UtcNow - lastReport > TimeSpan.FromMilliseconds(120))
                {
                    lastReport = DateTime.UtcNow;
                    var pct = stageStart + (stageEnd - stageStart) * readTotal / total;
                    var mb = readTotal / 1048576d;
                    var totalMb = total / 1048576d;
                    progress.Report(new ProgressInfo($"下载{label} {mb:0.0}/{totalMb:0.0} MB", pct));
                }
            }
        }

        if (TryParseSha1(sha1 ?? string.Empty, out var expected))
        {
            await using var checkStream = File.OpenRead(temp);
            var actual = await SHA1.HashDataAsync(checkStream, ct).ConfigureAwait(false);
            if (!actual.AsSpan().SequenceEqual(expected))
            {
                File.Delete(temp);
                throw new InvalidDataException("文件校验失败：" + Path.GetFileName(destination));
            }
        }

        File.Move(temp, destination, overwrite: true);
    }

    private static List<(string Url, string Path, string? Sha1)> CollectLibraryDownloads(JsonElement root, string librariesDir)
    {
        var jobs = new List<(string Url, string Path, string? Sha1)>();
        if (!root.TryGetProperty("libraries", out var libraries))
            return jobs;

        foreach (var library in libraries.EnumerateArray())
        {
            if (!RulesAllow(library))
                continue;

            var name = library.TryGetProperty("name", out var nameEl) ? nameEl.GetString() ?? string.Empty : string.Empty;
            if (!library.TryGetProperty("downloads", out var downloads))
            {
                // 少数库只有 name + url（maven 坐标），按 Maven 规则拼地址
                if (library.TryGetProperty("url", out var baseUrl) && baseUrl.GetString() is { Length: > 0 } baseText && name.Length > 0)
                {
                    var relative = MavenPath(name, null);
                    jobs.Add((baseText.TrimEnd('/') + "/" + relative.Replace('\\', '/'), Path.Combine(librariesDir, relative), null));
                }
                continue;
            }

            if (downloads.TryGetProperty("artifact", out var artifact)
                && artifact.TryGetProperty("url", out var artifactUrl)
                && artifactUrl.GetString() is { Length: > 0 } artifactUrlText)
            {
                var path = artifact.TryGetProperty("path", out var pathEl) && pathEl.GetString() is { Length: > 0 } pathText
                    ? pathText
                    : MavenPath(name, null);
                var sha1 = artifact.TryGetProperty("sha1", out var shaEl) ? shaEl.GetString() : null;
                jobs.Add((artifactUrlText, Path.Combine(librariesDir, path), sha1));
            }

            if (library.TryGetProperty("natives", out var natives)
                && natives.TryGetProperty("linux", out var linuxClassifier)
                && linuxClassifier.GetString() is { Length: > 0 } classifier
                && downloads.TryGetProperty("classifiers", out var classifiers)
                && classifiers.TryGetProperty(classifier, out var nativeInfo)
                && nativeInfo.TryGetProperty("url", out var nativeUrl)
                && nativeUrl.GetString() is { Length: > 0 } nativeUrlText)
            {
                var path = nativeInfo.TryGetProperty("path", out var nPath) && nPath.GetString() is { Length: > 0 } nPathText
                    ? nPathText
                    : MavenPath(name, classifier);
                var sha1 = nativeInfo.TryGetProperty("sha1", out var nSha) ? nSha.GetString() : null;
                jobs.Add((nativeUrlText, Path.Combine(librariesDir, path), sha1));
            }
        }

        return jobs.DistinctBy(j => j.Path).ToList();
    }

    private static string MavenPath(string name, string? fallbackClassifier)
    {
        var parts = name.Split(':');
        if (parts.Length < 3)
            return name.Replace(':', '/') + ".jar";
        var group = parts[0];
        var artifact = parts[1];
        var version = parts[2];
        var classifier = parts.Length > 3 ? parts[3] : fallbackClassifier;
        var file = artifact + "-" + version + (string.IsNullOrWhiteSpace(classifier) ? string.Empty : "-" + classifier) + ".jar";
        return Path.Combine(group.Replace('.', Path.DirectorySeparatorChar), artifact, version, file);
    }

    private static bool RulesAllow(JsonElement owner)
    {
        if (!owner.TryGetProperty("rules", out var rules) || rules.ValueKind != JsonValueKind.Array || rules.GetArrayLength() == 0)
            return true;

        var allowed = false;
        foreach (var rule in rules.EnumerateArray())
        {
            if (!RuleMatches(rule))
                continue;
            var action = rule.TryGetProperty("action", out var actionEl) ? actionEl.GetString() : "allow";
            allowed = !string.Equals(action, "disallow", StringComparison.OrdinalIgnoreCase);
        }
        return allowed;
    }

    private static bool RuleMatches(JsonElement rule)
    {
        if (rule.TryGetProperty("os", out var os))
        {
            if (os.TryGetProperty("name", out var nameEl)
                && !string.Equals(nameEl.GetString(), "linux", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            if (os.TryGetProperty("arch", out var archEl))
            {
                var arch = archEl.GetString();
                if (string.Equals(arch, "x86", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(arch, "i386", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(arch, "arm64", StringComparison.OrdinalIgnoreCase))
                    return false;
            }
        }

        if (rule.TryGetProperty("features", out var features) && features.ValueKind == JsonValueKind.Object)
        {
            foreach (var feature in features.EnumerateObject())
            {
                var expected = feature.Value.ValueKind == JsonValueKind.True;
                var actual = string.Equals(feature.Name, "has_custom_resolution", StringComparison.OrdinalIgnoreCase);
                if (expected != actual)
                    return false;
            }
        }

        return true;
    }

    private static IEnumerable<string> ResolveArguments(JsonElement array)
    {
        foreach (var element in array.EnumerateArray())
        {
            if (element.ValueKind == JsonValueKind.String)
            {
                var value = element.GetString();
                if (!string.IsNullOrEmpty(value))
                    yield return value;
                continue;
            }

            if (element.ValueKind != JsonValueKind.Object || !RulesAllow(element))
                continue;

            if (!element.TryGetProperty("value", out var valueEl))
                continue;
            if (valueEl.ValueKind == JsonValueKind.String)
            {
                var text = valueEl.GetString();
                if (!string.IsNullOrEmpty(text))
                    yield return text;
            }
            else if (valueEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in valueEl.EnumerateArray())
                {
                    var text = item.GetString();
                    if (!string.IsNullOrEmpty(text))
                        yield return text;
                }
            }
        }
    }

    private static string ReplacePlaceholders(string value, Dictionary<string, string> map)
    {
        foreach (var pair in map)
            value = value.Replace("${" + pair.Key + "}", pair.Value, StringComparison.Ordinal);
        return value;
    }

    private static string BuildClasspath(JsonElement root, string librariesDir, string clientJar)
    {
        var entries = new List<string> { clientJar };
        if (root.TryGetProperty("libraries", out var libraries))
        {
            foreach (var library in libraries.EnumerateArray())
            {
                if (!RulesAllow(library))
                    continue;

                var downloads = library.TryGetProperty("downloads", out var dl) ? dl : default;
                if (downloads.ValueKind == JsonValueKind.Object
                    && downloads.TryGetProperty("artifact", out var artifact)
                    && artifact.TryGetProperty("path", out var pathEl)
                    && pathEl.GetString() is { Length: > 0 } path)
                {
                    var full = Path.Combine(librariesDir, path);
                    if (File.Exists(full))
                        entries.Add(full);
                    continue;
                }

                if (library.TryGetProperty("name", out var nameEl) && nameEl.GetString() is { Length: > 0 } name)
                {
                    var full = Path.Combine(librariesDir, MavenPath(name, null));
                    if (File.Exists(full))
                        entries.Add(full);
                }
            }
        }
        return string.Join(Path.PathSeparator, entries.Distinct());
    }

    private static void ExtractNatives(JsonElement root, string librariesDir, string nativesDir)
    {
        if (Directory.Exists(nativesDir))
        {
            try { Directory.Delete(nativesDir, recursive: true); } catch { /* 重新覆盖即可 */ }
        }
        Directory.CreateDirectory(nativesDir);

        if (!root.TryGetProperty("libraries", out var libraries))
            return;

        foreach (var library in libraries.EnumerateArray())
        {
            if (!RulesAllow(library))
                continue;

            string? jarPath = null;
            var excludes = new List<string> { "META-INF/" };

            if (library.TryGetProperty("extract", out var extract)
                && extract.TryGetProperty("exclude", out var excludeArray)
                && excludeArray.ValueKind == JsonValueKind.Array)
            {
                excludes = excludeArray.EnumerateArray().Select(e => e.GetString() ?? string.Empty).Where(s => s.Length > 0).ToList();
                if (!excludes.Contains("META-INF/", StringComparer.OrdinalIgnoreCase))
                    excludes.Add("META-INF/");
            }

            if (library.TryGetProperty("downloads", out var downloads))
            {
                if (library.TryGetProperty("natives", out var natives)
                    && natives.TryGetProperty("linux", out var classifierEl)
                    && classifierEl.GetString() is { Length: > 0 } classifier
                    && downloads.TryGetProperty("classifiers", out var classifiers)
                    && classifiers.TryGetProperty(classifier, out var nativeInfo)
                    && nativeInfo.TryGetProperty("path", out var nativePathEl)
                    && nativePathEl.GetString() is { Length: > 0 } nativePath)
                {
                    jarPath = Path.Combine(librariesDir, nativePath);
                }
                else if (downloads.TryGetProperty("artifact", out var artifact)
                         && artifact.TryGetProperty("path", out var artifactPathEl)
                         && artifactPathEl.GetString() is { Length: > 0 } artifactPath
                         && artifactPath.Contains("natives-linux", StringComparison.OrdinalIgnoreCase))
                {
                    jarPath = Path.Combine(librariesDir, artifactPath);
                }
            }

            if (jarPath is null || !File.Exists(jarPath))
                continue;

            try
            {
                using var archive = ZipFile.OpenRead(jarPath);
                foreach (var entry in archive.Entries)
                {
                    if (string.IsNullOrEmpty(entry.Name))
                        continue;
                    if (excludes.Any(prefix => entry.FullName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
                        continue;
                    var destination = Path.GetFullPath(Path.Combine(nativesDir, entry.FullName));
                    if (!destination.StartsWith(Path.GetFullPath(nativesDir), StringComparison.Ordinal))
                        continue;
                    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                    entry.ExtractToFile(destination, overwrite: true);
                }
            }
            catch
            {
                // 单个原生库损坏不阻塞启动，Java 启动参数若缺库会给出明确报错
            }
        }
    }
}
