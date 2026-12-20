using System.Globalization;
using System.Text.RegularExpressions;

namespace CubeLauncher.Linux;

/// <summary>Linux 端 Cubi 的离线对话：不配置模型也能回答常见问题与日常闲聊。</summary>
public static class OfflineChat
{
    private sealed record Entry(string[] Keywords, string Answer);

    private static readonly Entry[] Entries =
    [
        new(["java", "jdk", "jre", "运行时"],
            "1.21 及以上建议 Java 21；1.18 ~ 1.20.4 用 Java 17；1.16.5 及更早用 Java 8。\nLinux 上可以安装 OpenJDK：Ubuntu / Debian 用 sudo apt install openjdk-17-jre-headless，然后在「设置」里确认 Java 路径。"),
        new(["内存", "分配", "卡顿", "掉帧", "outofmemory"],
            "8 GB 内存建议分配 3 ~ 4 GB，16 GB 建议 6 ~ 8 GB，不要超过物理内存的 60%。在「设置」里调整最大内存即可，内存不是越大越好。"),
        new(["mod", "模组", "冲突", "崩溃", "闪退", "报错", "日志"],
            "排查 Mod 冲突最快的办法是二分法：先留一半 Mod 启动，能进游戏说明问题在另一半，反复对半缩小范围。记得确认 Forge / Fabric / NeoForge 没有混装，以及 Mod 与游戏版本匹配。\n日志在游戏目录的 logs/latest.log。"),
        new(["forge", "fabric", "neoforge", "加载器"],
            "Fabric 轻量、启动快，适合新版本和优化 Mod；Forge 生态老，1.20.1 及以前的大型整合包常用；NeoForge 是 1.20.1 之后从 Forge 分出来的分支。同一实例只能装一种加载器。"),
        new(["整合包", "modpack", "curseforge"],
            "整合包包含游戏版本、加载器和一堆 Mod。这个 Linux 版本目前支持官方版本列表的下载与启动，整合包可以在桌面版安装后把实例目录复制到 Linux 的 .minecraft 下使用。"),
        new(["下载", "慢", "速度", "源"],
            "下载慢可以先确认网络；官方资源来自 piston-meta / resources.download.minecraft.net，国内访问可能较慢，失败的文件直接重试即可，已下载的文件会跳过。"),
        new(["账户", "账号", "离线", "正版", "登录"],
            "在「首页 → 账户」里填名字后点「添加离线账户」即可，离线账户适合单机和本地联机。Linux 版目前以离线账户为主，正版登录请在 Windows 版使用。"),
        new(["启动", "怎么玩", "怎么用", "打不开"],
            "先在「版本」页选择版本并点「下载」，下载完成后回到首页点「启动游戏」。如果提示找不到 Java，请先安装 OpenJDK 17 或 21，或在「设置」里填写 Java 路径（例如 /usr/bin/java）。"),
        new(["红石", "附魔", "末影龙", "下界", "末地"],
            "附魔台周围放 15 个书架可以解锁 30 级附魔；去末地需要末影之眼找到要塞；去下界用黑曜石搭框架并点燃。更详细的问题可以到桌面版问 Cubi。"),
        new(["你是谁", "cubi", "小库", "名字", "介绍"],
            "我是 Cubi，Cube Launcher Linux 版内置的助手。离线状态下可以回答启动器、Minecraft 常见问题和日常闲聊。"),
        new(["你好", "hi", "hello", "嗨", "在吗"],
            "在的，你好呀。想聊点什么？可以问我怎么装版本、Java 怎么选、Mod 冲突怎么排，也可以随便聊。"),
        new(["谢谢", "thanks", "感谢"],
            "不客气，能帮上忙就好。还有问题随时说。"),
        new(["再见", "拜拜", "bye", "晚安"],
            "好的，玩得开心，下次见。"),
        new(["笑话", "讲个段子", "逗我"],
            "苦力怕为什么不去参加聚会？它一激动，大家就都散了。"),
    ];

    private static readonly string[] Fallbacks =
    [
        "这个问题我离线时了解得还不够，可以换个说法，或者问我 Java、内存、Mod 排错、版本安装这些。",
        "我还没匹配到相关答案。你可以问我 Minecraft 的安装与排错，或者试试时间、日期和简单算术。",
        "离线模式能聊的范围有限。如果问的是启动器操作，可以补充一点上下文，我再想想。"
    ];

    public static string Reply(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return "想说点什么？直接打字就行。";

        var text = input.Trim();
        var lower = text.ToLowerInvariant();

        if (ContainsAny(lower, "几点", "时间", "日期", "几号", "星期几", "周几", "what time"))
        {
            var now = DateTime.Now;
            return $"现在是 {now:yyyy年M月d日} {CultureInfo.CurrentCulture.DateTimeFormat.GetDayName(now.DayOfWeek)}，{now:HH:mm:ss}。";
        }

        if (TryCompute(text, out var math))
            return $"{text} = {math}";

        if (ContainsAny(lower, "你好吗", "在干嘛"))
            return "我一直在，随时可以聊天。你今天过得怎么样？";
        if (ContainsAny(lower, "能做什么", "会什么", "怎么用", "帮助", "help"))
            return "我可以回答 Cube Launcher 与 Minecraft 的常见问题，比如 Java 版本、内存分配、Mod 冲突、下载与启动；也会报时、算简单算术、讲笑话。";

        var bestScore = 0;
        string? best = null;
        foreach (var entry in Entries)
        {
            var score = 0;
            foreach (var keyword in entry.Keywords)
            {
                if (keyword.Length < 3 && keyword.All(ch => ch < 128))
                {
                    if (Regex.IsMatch(lower, "(^|[^a-z0-9])" + Regex.Escape(keyword) + "([^a-z0-9]|$)"))
                        score += 1;
                }
                else if (lower.Contains(keyword, StringComparison.Ordinal))
                {
                    score += keyword.Length >= 3 ? 2 : 1;
                }
            }
            if (score > bestScore)
            {
                bestScore = score;
                best = entry.Answer;
            }
        }

        if (bestScore >= 2 && best is not null)
            return best;

        return Fallbacks[Math.Abs(text.GetHashCode()) % Fallbacks.Length];
    }

    private static bool ContainsAny(string text, params string[] keywords) =>
        keywords.Any(keyword => text.Contains(keyword, StringComparison.Ordinal));

    private static bool TryCompute(string text, out string result)
    {
        result = string.Empty;
        if (!Regex.IsMatch(text, @"^[\d\s+\-*/()%.^]+$"))
            return false;
        if (!Regex.IsMatch(text, @"\d") || !Regex.IsMatch(text, @"[+\-*/%.^]"))
            return false;
        try
        {
            var expression = text.Replace("^", "^^");
            // 只做四则运算，避免执行任意表达式
            if (expression.Contains("^^", StringComparison.Ordinal))
                return false;
            var table = new System.Data.DataTable();
            var value = table.Compute(text.Replace('%', '/'), null);
            if (value is null)
                return false;
            result = Convert.ToDouble(value, CultureInfo.InvariantCulture).ToString("0.######", CultureInfo.InvariantCulture);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
