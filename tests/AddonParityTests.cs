using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Xunit;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 2026-12-18 审查：测试集成工程自带一份 addons/dialogue_manager 副本
    /// （tests/Integration/addons/dialogue_manager），升级插件时极易只改一份。
    /// 这里按文件哈希逐文件对账两份目录：文件名集合与内容必须完全一致。
    /// </summary>
    public class AddonParityTests
    {
        [Fact]
        public void IntegrationAddonCopy_MatchesMainAddonByFileHash()
        {
            string root = FindRepoRoot();
            string mainDir = Path.Combine(root, "addons", "dialogue_manager");
            string copyDir = Path.Combine(root, "tests", "Integration", "addons", "dialogue_manager");
            Assert.True(Directory.Exists(mainDir), $"缺少插件目录：{mainDir}");
            Assert.True(Directory.Exists(copyDir), $"缺少集成测试插件副本：{copyDir}");

            Dictionary<string, string> main = HashTree(mainDir);
            Dictionary<string, string> copy = HashTree(copyDir);
            Assert.NotEmpty(main);

            string[] onlyMain = main.Keys.Except(copy.Keys).OrderBy(k => k).ToArray();
            string[] onlyCopy = copy.Keys.Except(main.Keys).OrderBy(k => k).ToArray();
            Assert.True(onlyMain.Length == 0 && onlyCopy.Length == 0,
                "两份 dialogue_manager 文件集合不一致：" +
                $"仅主目录有 [{string.Join(", ", onlyMain)}]；仅集成副本有 [{string.Join(", ", onlyCopy)}]");

            var mismatches = new List<string>();
            foreach (string relative in main.Keys.OrderBy(k => k))
            {
                if (!string.Equals(main[relative], copy[relative], StringComparison.Ordinal))
                    mismatches.Add(relative);
            }

            Assert.True(mismatches.Count == 0,
                "两份 dialogue_manager 内容哈希不一致（请同步 tests/Integration/addons/dialogue_manager）：" +
                string.Join(", ", mismatches));
        }

        private static Dictionary<string, string> HashTree(string dir)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string path in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
            {
                string relative = Path.GetRelativePath(dir, path).Replace('\\', '/');
                using FileStream stream = File.OpenRead(path);
                result[relative] = Convert.ToHexString(SHA256.HashData(stream));
            }

            return result;
        }

        private static string FindRepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "DormitoryNotesGodot.csproj"))
                    && Directory.Exists(Path.Combine(dir.FullName, "addons", "dialogue_manager")))
                {
                    return dir.FullName;
                }

                dir = dir.Parent;
            }

            throw new DirectoryNotFoundException(
                $"从 {AppContext.BaseDirectory} 向上未找到仓库根（DormitoryNotesGodot.csproj + addons/dialogue_manager）");
        }
    }
}
