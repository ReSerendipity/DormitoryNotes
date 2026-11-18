using System.IO;
using Godot;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// 取证截图统一输出根（§13/§14：禁止机器绝对路径进入可执行代码）。
    /// res:// 即工程根（= 仓库根），输出落仓库 reports/ 下；仅 dev 取证工具
    /// （--p1e-shot / --p1f-shot / --p2w-shot / --p2-geometry / --p2-props / --p3-evidence 门控）使用。
    /// </summary>
    internal static class ReportPaths
    {
        private const string ReportsRoot = "reports";

        internal static string ShotFile(string fileName)
        {
            return Path.Combine(ProjectSettings.GlobalizePath("res://"), ReportsRoot, fileName);
        }

        internal static string ShotDir(string subDir)
        {
            return Path.Combine(ProjectSettings.GlobalizePath("res://"), ReportsRoot, subDir);
        }
    }
}
