using System;
using System.Collections.Generic;
using System.IO;
using Xunit;
using DormitoryNotes.UI;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 2026-12-28：HUD / 触屏自绘 SVG 图标集（assets/ui/hud_icons/，项目自有，无第三方许可）。
    /// 只测纯逻辑映射与文件在盘/内容格式，不依赖 Godot 运行时（Texture 导入由 AUD-829 / P1a 在 Godot 内核对）。
    /// </summary>
    public class HudIconsTests
    {
        private static string FindRepoRoot()
        {
            string? dir = AppContext.BaseDirectory;
            for (int i = 0; i < 12 && !string.IsNullOrEmpty(dir); i++)
            {
                if (File.Exists(Path.Combine(dir, "project.godot")))
                    return dir;
                dir = Path.GetDirectoryName(dir);
            }
            // 兜底：测试运行目录在 tests/bin/... 下，逐级向上找不到时用当前目录再拼一层。
            return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        }

        [Fact]
        public void FileName_MapsAllSevenKinds_UniquelyAndConsistently()
        {
            var expected = new Dictionary<HudGlyphKind, string>
            {
                [HudGlyphKind.Backpack] = "backpack",
                [HudGlyphKind.Quest] = "quest",
                [HudGlyphKind.Map] = "map",
                [HudGlyphKind.Settings] = "settings",
                [HudGlyphKind.Run] = "run",
                [HudGlyphKind.Crouch] = "crouch",
                [HudGlyphKind.Stamina] = "stamina",
            };
            var seen = new HashSet<string>();
            foreach (HudGlyphKind kind in Enum.GetValues<HudGlyphKind>())
            {
                Assert.True(expected.TryGetValue(kind, out string? file), $"未覆盖 {kind}");
                Assert.Equal(file, HudIcons.FileName(kind));
                Assert.True(seen.Add(HudIcons.FileName(kind)), $"重复图标名 {HudIcons.FileName(kind)}");
                Assert.Equal("res://assets/ui/hud_icons/" + file + ".svg", HudIcons.PathOf(kind));
            }
            Assert.Equal(7, seen.Count);
        }

        [Fact]
        public void AllNames_Has12Unique_AndIncludesAllHudAndTouchNames()
        {
            var all = new HashSet<string>(HudIcons.AllNames);
            Assert.Equal(12, HudIcons.AllNames.Length);
            Assert.Equal(12, all.Count);
            foreach (HudGlyphKind kind in Enum.GetValues<HudGlyphKind>())
                Assert.Contains(HudIcons.FileName(kind), all);
            Assert.Equal(7, HudIcons.TouchNames.Length);
            Assert.Equal(7, new HashSet<string>(HudIcons.TouchNames).Count);
            foreach (string touch in HudIcons.TouchNames)
                Assert.Contains(touch, all);
            foreach (string touch in new[] { "jump", "interact", "crouch", "run", "view", "pause", "move" })
                Assert.Contains(touch, new HashSet<string>(HudIcons.TouchNames));
        }

        [Fact]
        public void AllSvgFiles_ExistOnDisk_AndAreWhiteStrokeVectorIcons()
        {
            string root = FindRepoRoot();
            foreach (string name in HudIcons.AllNames)
            {
                string path = Path.Combine(root, "assets", "ui", "hud_icons", name + ".svg");
                Assert.True(File.Exists(path), $"SVG 缺失：{path}");
                string svg = File.ReadAllText(path);
                Assert.Contains("<svg", svg);
                Assert.Contains("viewBox=\"0 0 24 24\"", svg);
                Assert.Contains("#FFFFFF", svg);
                Assert.DoesNotContain("<image", svg);
            }
        }
    }
}