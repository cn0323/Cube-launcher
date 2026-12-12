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
using System.Media;

namespace Launcher.App.Media;

/// <summary>
/// 木鱼音效。不附带 wav 资源，启动时按公式合成几段「笃」声放进内存，
/// 连击时轮换使用，音高依次略高，听起来不至于像复读机。
/// </summary>
internal static class MercyBellSound
{
    private const int VariantCount = 6;
    private const int SampleRate = 44100;

    private static readonly Lazy<SoundPlayer?[]> Players = new(BuildPlayers, isThreadSafe: true);

    public static void Play(int hitCount)
    {
        var players = Players.Value;
        if (players.Length == 0)
            return;

        var index = Math.Abs(hitCount) % players.Length;
        try
        {
            // Play 是异步的，连续点击会打断上一次，正好符合连续敲的听感。
            players[index]?.Play();
        }
        catch
        {
            // 没有音频设备时静音处理，不能因为音效把点击流程搞崩。
        }
    }

    private static SoundPlayer?[] BuildPlayers()
    {
        var players = new SoundPlayer?[VariantCount];

        for (var i = 0; i < VariantCount; i++)
        {
            try
            {
                var player = new SoundPlayer(new MemoryStream(CreateWave(i)));
                player.Load();
                players[i] = player;
            }
            catch
            {
                // 单个变体失败就少一个音色，其余照常。
            }
        }

        return players;
    }

    /// <summary>合成一段 16bit / 44.1kHz 单声道 PCM。</summary>
    private static byte[] CreateWave(int variant)
    {
        const double durationSeconds = 0.26;
        var sampleCount = (int)(SampleRate * durationSeconds);
        var samples = new short[sampleCount];

        // 每敲一下升 3.5%，敲到第六下回到起点，听感上是自然的连击。
        var pitch = 1.0 + variant * 0.035;
        var baseFrequency = 432 * pitch;
        var random = new Random(20260101 + variant);

        for (var i = 0; i < sampleCount; i++)
        {
            var t = i / (double)SampleRate;

            // 木鱼是闷响：基频衰减最快，泛音更短，整体 0.25 秒内收干净。
            var tone =
                Math.Sin(2 * Math.PI * baseFrequency * t) * Math.Exp(-t * 21) * 0.62 +
                Math.Sin(2 * Math.PI * baseFrequency * 2.41 * t) * Math.Exp(-t * 33) * 0.24 +
                Math.Sin(2 * Math.PI * baseFrequency * 3.87 * t) * Math.Exp(-t * 46) * 0.12;

            // 起手那一下的短噪声，是「笃」而不是「嗡」的关键。
            var noise = (random.NextDouble() * 2 - 1) * Math.Exp(-t * 240) * 0.5;

            // 2ms 淡入，避免波形从 0 直接跳变产生爆音。
            var fadeIn = Math.Min(1, t / 0.002);

            var value = (tone + noise) * fadeIn;
            samples[i] = (short)Math.Clamp(value * short.MaxValue * 0.72, short.MinValue, short.MaxValue);
        }

        return BuildWaveFile(samples);
    }

    private static byte[] BuildWaveFile(short[] samples)
    {
        var dataSize = samples.Length * sizeof(short);
        var buffer = new byte[44 + dataSize];

        using var stream = new MemoryStream(buffer);
        using var writer = new BinaryWriter(stream);

        writer.Write("RIFF"u8.ToArray());
        writer.Write(36 + dataSize);
        writer.Write("WAVE"u8.ToArray());

        writer.Write("fmt "u8.ToArray());
        writer.Write(16);                     // fmt 块长度
        writer.Write((short)1);               // PCM
        writer.Write((short)1);               // 单声道
        writer.Write(SampleRate);
        writer.Write(SampleRate * sizeof(short));  // 字节率
        writer.Write((short)sizeof(short));        // 块对齐
        writer.Write((short)16);              // 位深

        writer.Write("data"u8.ToArray());
        writer.Write(dataSize);

        foreach (var sample in samples)
            writer.Write(sample);

        writer.Flush();
        return buffer;
    }
}
