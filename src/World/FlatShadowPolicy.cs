using Godot;
using System.Linq;

namespace DormitoryNotes.World
{
    /// <summary>
    /// S18-P1①：贴地装饰层不投影。
    ///
    /// 标线（6 道斑马线 + 停止线）、路缘石、排水篦、墙外电线都是贴地薄片或细线：
    /// 任何时段都看不出自己的影子，却各自要在阴影 pass 里占一份 draw。
    /// 21:30 太阳压到 8° 时，这几件的影子还全落在自己脚下那一格里。
    ///
    /// 只按节点名前缀认件，不动承重几何（墙/楼板/窗框/灯杆/树仍投影）；
    /// 与 VisualMeshBatcher 的 (材质|层|CastShadow) 分批键兼容——摘掉后这几批
    /// 少一个阴影变体，主 pass 的合批不受影响。
    ///
    /// 同二进制 A/B 用 `--perf-keepflat` 跳过。
    /// </summary>
    internal static class FlatShadowPolicy
    {
        private static readonly string[] Tokens =
        {
            "Vis_RoadMarkings", "Site_CurbLine", "Site_DrainGrates", "UtilityWire",
        };

        public static void Apply(Node root)
        {
            if (OS.GetCmdlineUserArgs().Contains("--perf-keepflat"))
            {
                GD.Print("FLAT_SHADOW skipped=--perf-keepflat");
                return;
            }
            int off = Pass(root, false);
            // P1a 的夹具场景也会挂本节点（那里没有这批件），只在真场景打印，免刷屏。
            if (off > 0)
                GD.Print($"FLAT_SHADOW off={off}");
        }

        private static int Pass(Node node, bool inherited)
        {
            bool flat = inherited;
            if (!flat)
            {
                string name = node.Name;
                foreach (string token in Tokens)
                {
                    if (name.StartsWith(token, System.StringComparison.Ordinal))
                    {
                        flat = true;
                        break;
                    }
                }
            }
            int off = 0;
            if (flat && node is GeometryInstance3D gi
                && gi.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off)
            {
                gi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                off++;
            }
            foreach (Node child in node.GetChildren())
                off += Pass(child, flat);
            return off;
        }
    }
}
