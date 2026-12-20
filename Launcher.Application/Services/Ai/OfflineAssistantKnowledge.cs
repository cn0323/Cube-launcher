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
using System.Text;
using System.Text.RegularExpressions;

namespace Launcher.Application.Services.Ai;

/// <summary>
/// 未配置在线模型时的本地对话与知识库。除了启动器操作知识，还覆盖日常寒暄、
/// 时间日期、简单算术和 Minecraft 常见问题，用关键词打分与少量动态应答，
/// 保证不填模型也能正常聊天。
/// </summary>
internal static class OfflineAssistantKnowledge
{
    private sealed record Entry(string[] Keywords, string Answer);

    private const int MinimumScore = 2;

    private static readonly string[] Jokes =
    [
        "为什么 Minecraft 里没人迷路？因为到处都是方块坐标，走两步就数回来了。",
        "苦力怕为什么不去参加聚会？它一激动，大家就都散了。",
        "末影人最讨厌别人盯着它看，所以它只适合当背景板。",
        "有人问铁砧为什么那么重——因为它身上背着所有玩家的附魔梦。",
        "红石电路最常说的一句话：不是我不亮，是你中继器放反了。"
    ];

    private static readonly string[] Comforts =
    [
        "先歇一会儿吧。喝口水、活动下肩膀，游戏和问题都可以等会儿再处理。",
        "听起来有点累。要不先离开屏幕几分钟，回来再一起想下一步？",
        "别急，我在。想吐槽或者理一理思路都可以，慢慢说。"
    ];

    private static readonly string[] Praises =
    [
        "被夸到了，谢谢。需要我帮忙看点什么直接说就行。",
        "嘿嘿，能帮上忙就好。还有别的想聊的吗？",
        "谢谢认可！我会继续把 Cube Launcher 相关的问题答清楚。"
    ];

    private static readonly string[] Fallbacks =
    [
        "这个问题我离线时了解得还不够。不过启动器、Minecraft、配置排查以及日常闲聊我都能接，可以换个说法或换个话题试试。",
        "这句我暂时答不太上来。可以问我 Minecraft 怎么装、Mod 怎么排错、内存怎么分、Java 选哪个版本，或者随便聊聊。",
        "离线模式下我能聊的范围有限，这次没匹配到合适的知识。你可以直接问我启动器里的具体操作，也可以到设置里填一个在线模型解锁更多回答。"
    ];

    private static readonly Entry[] Entries =
    [
        new(
            ["java", "jdk", "jre", "运行时", "版本不匹配", "unsupported class"],
            """
            不同游戏版本需要的 Java 版本不一样，装错了会直接闪退或报 UnsupportedClassVersionError：

            • 1.21 及以上 → Java 21
            • 1.20.5 ~ 1.20.6 → Java 21
            • 1.18 ~ 1.20.4 → Java 17
            • 1.17 → Java 16 或 17
            • 1.16.5 及更早 → Java 8

            在「设置 → Java」里可以让启动器自动扫描本机 Java；也可以在「实例设置 → Java 与内存」里给单个实例单独指定。
            启动器内置了 Java 下载，扫描不到合适版本时点一下就能装。
            """),

        new(
            ["内存", "分配", "卡顿", "掉帧", "outofmemory", "内存不足", "heap", "帧率", "fps"],
            """
            内存给太多反而更卡，因为 GC 回收时间会变长。推荐值：

            • 8 GB 物理内存 → 分配 3 ~ 4 GB
            • 16 GB → 分配 6 ~ 8 GB
            • 32 GB 及以上 → 分配 8 ~ 10 GB

            不要超过物理内存的 60%。原版 1.20 分配 2 GB 就够，装了几百个 Mod 再往上加。
            位置：「实例设置 → Java 与内存」，也可以在「设置 → 启动内存」里改默认值。

            如果还是卡，优先装优化 Mod（Sodium / Lithium），比加内存有效得多。
            """),

        new(
            ["mod", "模组", "冲突", "崩溃", "闪退", "报错", "crash", "不兼容", "依赖", "日志", "latest.log"],
            """
            排查 Mod 问题的顺序（从快到慢）：

            1. 看崩溃报告：实例设置里可以打开日志目录，latest.log 末尾通常直接写着哪个 Mod 出错。
            2. 二分法定位：把 Mod 分成两半，先只留一半启动，能进游戏说明问题在另一半，反复对半缩小范围。
            3. 缺依赖是最常见的原因，Forge 缺前置会在日志里写 Missing or unsupported mandatory dependencies。
            4. 确认加载器没混装：Forge 的 Mod 放进 Fabric 实例一定崩，两者不能共存。
            5. 检查 Mod 与游戏版本是否对应，1.20.1 的 Mod 丢进 1.21 基本都会崩。

            启动器在启动前会做一次文件校验，缺库文件会自动补，但 Mod 之间的兼容性需要你自己判断。
            """),

        new(
            ["forge", "fabric", "neofore", "neoforge", "quilt", "加载器", "loader"],
            """
            Forge / Fabric / NeoForge 的区别可以这样记：

            • Fabric：轻量、启动快，适合新版本和高帧率优化，Mod 生态偏新。
            • Forge：老牌、Mod 数量多，大型整合包常用，1.20.1 及以前尤其多。
            • NeoForge：1.20.1 之后从 Forge 分出来的分支，新版本大型整合包更常见。

            同一个实例只装一种加载器。安装入口在「下载」页，选好版本和加载器版本即可。
            装整合包时不用纠结，整合包会自带对应的加载器。
            """),

        new(
            ["整合包", "modpack", "curseforge", "装包", "整合"],
            """
            安装整合包有两种方式：

            • 在线：左侧「下载」→ 切到「整合包」→ 搜索名字 → 选版本 → 安装，启动器会自动下载依赖和配置。
            • 本地：直接把 .zip 整合包拖进启动器窗口，会弹出导入确认；也可以在「下载」页用「导入本地整合包」。

            安装完成后实例会出现在「游戏设置」列表里，第一次启动前建议先确认 Java 版本是否匹配。
            整合包体积大，如果下载慢，到「设置 → 下载」把下载源切成 BMCLAPI。
            """),

        new(
            ["下载慢", "速度", "镜像", "bmclapi", "下载源", "卡住", "限速"],
            """
            下载慢通常是源的问题，不是网络本身：

            • 「设置 → 下载 → 下载源」切换到 BMCLAPI，国内速度一般能快几倍。
            • 并发数调高到 64 左右，线程太多反而会被限速。
            • 如果某一步长时间卡在 0%，多半是单个文件超时，点重试即可，已下载的文件不会重下。
            • 公司/校园网可能拦了部分域名，可以试试换网络。

            下载任务在左侧「下载任务」里能看到每个文件的进度和失败原因。
            """),

        new(
            ["皮肤", "skin", "披风", "cape", "换皮肤"],
            """
            换皮肤：「账户」页选中账户 → 右侧「更换皮肤」→ 上传 64×64 的 PNG，或者直接把图片拖到左侧预览区。
            左侧大图可以按住拖动，上下左右都能看，右下角会同步预览披风。

            注意：正版账户上传皮肤会同步到 Mojang 服务器，进服务器别人也能看到；
            离线账户的皮肤只在本机生效。
            """),

        new(
            ["正版", "登录", "微软", "账号", "账户", "离线登录", "认证", "xbox"],
            """
            账户页支持两种账户：

            • 微软正版：点「添加账户」→ 微软登录，会打开浏览器授权，登录后能进正版服务器。
            • 离线账户：只填用户名，适合单机和本地联机，不能进正版服。

            如果微软登录一直转圈，多半是网络问题，可以挂代理后重试；令牌过期时启动器会自动刷新，
            刷新失败会提示重新登录，不会影响已安装的游戏。
            """),

        new(
            ["联机", "多人", "服务器", "好友", "terracotta", "局域网", "红石", "join"],
            """
            联机有两种：

            • 加入服务器：「多人游戏」里填地址，或者从实例设置里配置默认自动加入的服务器。
            • 创建房间：「多人游戏 → 创建房间」，走 Terracotta 中转，不需要公网 IP，把房间号发给朋友即可。
              第一次使用需要同意一份协议。

            双方的游戏版本和 Mod 必须一致，否则会提示协议不兼容。
            另外网站里提供了红石联机的使用说明，它是第三方服务，和启动器没有隶属关系。
            """),

        new(
            ["光影", "shader", "optifine", "iris", "画质"],
            """
            光影需要先装渲染前置：

            • Fabric 实例 → 装 Iris
            • Forge 实例 → 装 OptiFine（或 Oculus）

            前置装好后，把光影包（.zip）放到实例目录的 shaderpacks 文件夹，
            或者在「资源 → 光影」里直接安装。进游戏后在「选项 → 视频设置 → 光影」里选择。

            光影很吃显卡，集显建议先用低配光影试。
            """),

        new(
            ["材质包", "资源包", "texture", "resourcepack", "材质"],
            """
            材质包有两种装法：

            • 在「资源中心 → 材质包」里选好后直接安装到实例。
            • 手动把 .zip 放进实例目录的 resourcepacks 文件夹，进游戏「选项 → 资源包」启用。

            材质包版本要和游戏版本对得上；如果显示红色不兼容，多半是 pack_format 不同，可以找对应版本或更新材质包。
            """),

        new(
            ["备份", "存档", "回滚", "恢复", "world", "saves"],
            """
            备份在「实例设置 → 备份」里，可以手动备份，也可以在启动前自动备份。

            存档目录默认在实例目录的 saves 文件夹，启动器「资源 → 世界」里可以直接打开。
            误删了存档先别写盘，去备份列表里找最近的还原点。

            切换 Minecraft 目录时启动器不会动原目录里的文件，换回来还在。
            """),

        new(
            ["更新", "升级", "新版本", "检查更新"],
            """
            启动器默认在启动时检查更新，也可以在「设置 → 关于」里手动点「检查更新」。

            更新会替换启动器本体，不会动你的实例、存档和账户。
            如果更新后打不开，可以在设置里回退，或者重新下载完整包覆盖安装。
            """),

        new(
            ["附魔", "enchant", "经验", "等级"],
            """
            附魔台需要书架围着才有高级附魔：15 个书架可以解锁 30 级附魔，书架和附魔台之间隔一格空气。
            想精准拿某个附魔，用铁砧把附魔书打上去更稳，也更省经验。
            经验不够时可以去刷怪塔、下界要塞或者村民交易。
            """),

        new(
            ["红石", "redstone", "活塞", "中继器", "比较器", "电路"],
            """
            红石入门抓住三件事就够了：

            • 信号最远传 15 格，超了用中继器续，中继器还能调延迟。
            • 比较器可以比较信号强度，也用来检测箱子、漏斗里的物品数量。
            • 活塞推不动黑曜石、基岩和带方块的容器（Java 版里箱子需要留空位）。

            遇到电路不工作，先检查中继器方向（箭头朝向输出）和是否被强充能。
            想查具体结构，可以到「资源中心」找红石教程或存档。
            """),

        new(
            ["末影龙", "末地", "末影人", "下界", "要塞", "地狱", "portal", "传送门"],
            """
            去末地需要：末影之眼找要塞 → 找到传送门框架 → 每个框架塞一颗末影之眼（通常 12 颗）。
            末影之眼可以打末影人掉落，或者和牧师村民交易。

            去下界需要 10 个黑曜石搭框架（角上可以省），用打火石点燃。
            第一次去下界建议带金装备，防止猪灵主动攻击。
            """),

        new(
            ["种子", "seed", "地图", "坐标", "stronghold"],
            """
            新建世界时可以填种子，同一个种子在不同版本生成的地形可能不同。
            找要塞可以扔末影之眼，眼睛飞的方向就是要塞方向，到附近多扔几颗交叉定位。
            游戏内按 F3 能看到当前坐标和区块信息（Java 版）。
            """),

        new(
            ["命令", "指令", "command", "/tp", "/give", "/gamemode"],
            """
            常用指令：

            • /gamemode creative 或 survival 切换模式（需要作弊权限）
            • /tp x y z 传送到坐标
            • /give @s minecraft:diamond 64 给自己物品
            • /time set day 设为白天，/weather clear 放晴
            • /locate structure minecraft:fortress 查找结构

            单人世界在创建时开启「允许作弊」；服务器需要 OP 权限。
            """),

        new(
            ["服务器", "开服", "server", "端口", "内网穿透"],
            """
            自己开服最简单的方式：

            1. 从官网或「下载」页下载对应版本的 server.jar。
            2. 新建文件夹放进去，先运行一次生成 eula.txt，把 eula=false 改成 true。
            3. 写一个启动脚本运行 java -Xmx4G -jar server.jar nogui。
            4. 外网联机需要在路由器做端口映射（默认 25565），或者用内网穿透 / 联机工具。

            朋友之间临时玩一下，直接用启动器的「联机 → 创建房间」更省事。
            """),

        new(
            ["是", "你是谁", "名字", "介绍一下自己", "cubi", "小库", "助手", "介绍"],
            """
            我是 Cubi，Cube Launcher 内置的助手，现在走本地离线知识库，不需要配置模型也能陪你聊。

            启动器的用法、Minecraft 的安装和排错、Java 与内存搭配、Mod 冲突排查都可以问我；
            时间日期、简单算术、讲个笑话也没问题。

            想让我回答更开放的问题，可以到「Cubi → 设置」填一个兼容 OpenAI 协议的接口，之后就能自由对话。
            """),

        new(
            ["你好", "hi", "hello", "在吗", "嗨", "哈喽", "早上好", "晚上好"],
            """
            在的，你好呀。今天想聊点什么？

            可以直接问 Minecraft 或启动器相关的问题，比如「1.20.1 用哪个 Java」「装了很多 Mod 很卡怎么办」，
            也可以随便聊聊。
            """),

        new(
            ["谢谢", "thanks", "thank you", "感谢", "多谢"],
            """
            不客气，能帮到你就好。还有别的问题随时说。
            """),

        new(
            ["再见", "拜拜", "bye", "晚安", "下了"],
            """
            好的，晚安好梦，或者玩得开心。下次有问题再来找 Cubi。
            """),

        new(
            ["你好吗", "最近怎么样", "在干嘛", "你在干嘛", "在不在"],
            """
            我一直在，状态不错，随时可以开始聊天。你今天过得怎么样？
            """),

        new(
            ["能做什么", "会什么", "有什么功能", "怎么用", "帮助", "help", "能干什么"],
            """
            离线状态下我可以：

            • 回答 Cube Launcher 的使用问题：安装、启动、更新、账户、联机、备份
            • 回答 Minecraft 常见问题：Java 版本、内存、Mod 冲突、整合包、附魔、红石、开服
            • 日常对话：问候、时间日期、简单算术、讲笑话、陪你聊聊

            也可以点输入框上方的快捷问题，或者直接打字问我。
            """
        )
    ];

    /// <summary>
    /// 按意图与关键词命中打分，取得分最高且达到阈值的条目；
    /// 时间、日期、算术和随机事件直接动态回答，不依赖模型。
    /// </summary>
    public static string Answer(string question)
    {
        if (string.IsNullOrWhiteSpace(question))
            return Fallbacks[0];

        var trimmed = question.Trim();
        var normalized = trimmed.ToLowerInvariant();

        if (TryAnswerDynamic(trimmed, normalized, out var dynamicAnswer))
            return dynamicAnswer;

        var bestScore = 0;
        string? bestAnswer = null;

        foreach (var entry in Entries)
        {
            var score = 0;
            foreach (var keyword in entry.Keywords)
            {
                if (ContainsKeyword(trimmed, normalized, keyword))
                    score += keyword.Length >= 3 ? 2 : 1;
            }

            if (score > bestScore)
            {
                bestScore = score;
                bestAnswer = entry.Answer;
            }
        }

        if (bestScore >= MinimumScore)
            return bestAnswer!;

        // 没命中知识条目时，按语气给出更自然的兜底回应，而不是生硬地拒答。
        if (normalized.Contains("?", StringComparison.Ordinal)
            || trimmed.EndsWith('？')
            || trimmed.EndsWith('?')
            || trimmed.Contains("吗", StringComparison.Ordinal)
            || normalized.StartsWith("怎么", StringComparison.Ordinal)
            || normalized.StartsWith("如何", StringComparison.Ordinal)
            || normalized.StartsWith("为什么", StringComparison.Ordinal))
        {
            return Fallbacks[0] + "\n\n你也可以补充一点上下文，比如在做什么操作、装了什么 Mod、报了什么错。";
        }

        return Fallbacks[Math.Abs(trimmed.GetHashCode()) % Fallbacks.Length];
    }

    private static bool TryAnswerDynamic(string trimmed, string normalized, out string answer)
    {
        // 时间 / 日期
        if (ContainsAny(normalized, "几点", "什么时间", "现在时间", "what time", "几号", "日期", "星期几", "礼拜几", "周几", "what day"))
        {
            var now = DateTime.Now;
            var culture = CultureInfo.CurrentCulture;
            var dateText = now.ToString("yyyy年M月d日", culture);
            var dayText = culture.DateTimeFormat.GetDayName(now.DayOfWeek);
            var timeText = now.ToString("HH:mm:ss", culture);
            answer = $"现在是 {dateText} {dayText}，{timeText}。";
            return true;
        }

        // 算术：仅包含数字、运算符和括号时尝试计算
        if (TryEvaluateArithmetic(trimmed, out var mathResult))
        {
            answer = $"{trimmed} = {mathResult}";
            return true;
        }

        // 随机娱乐
        if (ContainsAny(normalized, "抛硬币", "投硬币", "正反面"))
        {
            answer = Random.Shared.Next(2) == 0 ? "硬币落下——正面。" : "硬币落下——反面。";
            return true;
        }

        if (ContainsAny(normalized, "骰子", "掷骰", "roll"))
        {
            answer = $"骰子滚了一下，点数是 {Random.Shared.Next(1, 7)}。";
            return true;
        }

        if (ContainsAny(normalized, "笑话", "讲个段子", "逗我", "joke"))
        {
            answer = Jokes[Random.Shared.Next(Jokes.Length)];
            return true;
        }

        if (ContainsAny(normalized, "心情不好", "难过", "好累", "压力大", "烦", "焦虑", "不开心", "想哭"))
        {
            answer = Comforts[Random.Shared.Next(Comforts.Length)];
            return true;
        }

        if (ContainsAny(normalized, "你真棒", "厉害", "牛啊", "真聪明", "太强了", "good job", "awesome"))
        {
            answer = Praises[Random.Shared.Next(Praises.Length)];
            return true;
        }

        answer = string.Empty;
        return false;
    }

    private static bool ContainsAny(string text, params string[] keywords)
    {
        foreach (var keyword in keywords)
        {
            if (text.Contains(keyword, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    private static bool ContainsKeyword(string original, string normalized, string keyword)
    {
        // 纯 ASCII 关键词要求词边界，避免 "hi" 命中 "this" 之类。
        if (keyword.All(ch => ch < 128))
        {
            var index = 0;
            while ((index = normalized.IndexOf(keyword, index, StringComparison.Ordinal)) >= 0)
            {
                var leftOk = index == 0 || !char.IsLetterOrDigit(normalized[index - 1]);
                var end = index + keyword.Length;
                var rightOk = end >= normalized.Length || !char.IsLetterOrDigit(normalized[end]);
                if (leftOk && rightOk)
                    return true;
                index = end;
            }

            return false;
        }

        return original.Contains(keyword, StringComparison.Ordinal)
            || normalized.Contains(keyword, StringComparison.Ordinal);
    }

    private static bool TryEvaluateArithmetic(string input, out string result)
    {
        result = string.Empty;
        var builder = new StringBuilder();
        var hasOperator = false;
        var hasDigit = false;

        foreach (var ch in input)
        {
            if (char.IsDigit(ch) || ch == '.')
            {
                hasDigit = true;
                builder.Append(ch);
            }
            else if (ch is '+' or '-' or '*' or '/' or '×' or '÷' or '(' or ')' or '%' or '^')
            {
                if (ch is '+' or '-' or '*' or '/' or '×' or '÷' or '%' or '^')
                    hasOperator = true;
                builder.Append(ch switch
                {
                    '×' => '*',
                    '÷' => '/',
                    _ => ch
                });
            }
            else if (ch == '=' || char.IsWhiteSpace(ch) || ch is '算' or '一' or '下' or '等' or '于' or '几' or '多' or '少' or '？' or '?')
            {
                continue;
            }
            else
            {
                return false;
            }
        }

        if (!hasDigit || !hasOperator)
            return false;

        try
        {
            var parser = new ArithmeticParser(builder.ToString());
            var value = parser.Parse();
            if (double.IsNaN(value) || double.IsInfinity(value))
                return false;

            result = Math.Abs(value - Math.Round(value)) < 1e-10
                ? ((long)Math.Round(value)).ToString(CultureInfo.InvariantCulture)
                : value.ToString("0.######", CultureInfo.InvariantCulture);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
        catch (DivideByZeroException)
        {
            result = "除数不能是 0 哦。";
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    /// <summary>极简四则运算解析器，只接受数字与 + - * / % ^ 和括号。</summary>
    private sealed class ArithmeticParser(string expression)
    {
        private int position;

        public double Parse()
        {
            var value = ParseExpression();
            SkipSpaces();
            if (position < expression.Length)
                throw new FormatException("Unexpected trailing characters.");
            return value;
        }

        private double ParseExpression()
        {
            var value = ParseTerm();
            while (true)
            {
                SkipSpaces();
                if (TryConsume('+'))
                    value += ParseTerm();
                else if (TryConsume('-'))
                    value -= ParseTerm();
                else
                    return value;
            }
        }

        private double ParseTerm()
        {
            var value = ParsePower();
            while (true)
            {
                SkipSpaces();
                if (TryConsume('*'))
                    value *= ParsePower();
                else if (TryConsume('/'))
                {
                    var divisor = ParsePower();
                    if (divisor == 0)
                        throw new DivideByZeroException();
                    value /= divisor;
                }
                else if (TryConsume('%'))
                {
                    var divisor = ParsePower();
                    if (divisor == 0)
                        throw new DivideByZeroException();
                    value %= divisor;
                }
                else
                    return value;
            }
        }

        private double ParsePower()
        {
            var value = ParseUnary();
            SkipSpaces();
            if (TryConsume('^'))
                return Math.Pow(value, ParsePower());
            return value;
        }

        private double ParseUnary()
        {
            SkipSpaces();
            if (TryConsume('-'))
                return -ParseUnary();
            if (TryConsume('+'))
                return ParseUnary();
            return ParsePrimary();
        }

        private double ParsePrimary()
        {
            SkipSpaces();
            if (TryConsume('('))
            {
                var value = ParseExpression();
                SkipSpaces();
                if (!TryConsume(')'))
                    throw new FormatException("Missing closing parenthesis.");
                return value;
            }

            var start = position;
            while (position < expression.Length
                   && (char.IsDigit(expression[position]) || expression[position] == '.'))
            {
                position++;
            }

            if (start == position)
                throw new FormatException("Expected number.");

            if (!double.TryParse(
                    expression.AsSpan(start, position - start),
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out var number))
            {
                throw new FormatException("Invalid number.");
            }

            return number;
        }

        private bool TryConsume(char ch)
        {
            if (position < expression.Length && expression[position] == ch)
            {
                position++;
                return true;
            }

            return false;
        }

        private void SkipSpaces()
        {
            while (position < expression.Length && char.IsWhiteSpace(expression[position]))
                position++;
        }
    }

    /// <summary>
    /// 首次进入页面时的欢迎语。它与具体问题无关，因此单独提供。
    /// </summary>
    public static string Greeting =>
        """
        嗨，我是 Cubi，Cube Launcher 的助手。

        不配置模型也能直接聊：Minecraft 安装、Java 与内存、Mod 冲突、整合包、红石和开服都能问，
        有问题直接打字，或者点下面的快捷问题。
        """;

    /// <summary>
    /// 建议问题，供空状态下的快捷按钮使用。
    /// </summary>
    public static IReadOnlyList<string> Suggestions { get; } =
    [
        "1.20.1 该用哪个 Java 版本？",
        "装了很多 Mod 很卡，内存怎么分？",
        "Forge 和 Fabric 有什么区别？",
        "游戏一启动就闪退，怎么排查？"
    ];
}
