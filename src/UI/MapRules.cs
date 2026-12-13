namespace DormitoryNotes.UI
{
    /// <summary>
    /// 地图目标标记的纯逻辑口径（双轨直测见 tests/MapTargetMarkerTests.cs）。
    /// 骨架阶段：不加楼层标注。
    /// </summary>
    public static class MapRules
    {
        /// <summary>标记文案。地图是 x/z 俯视，楼层信息只能靠文案补。</summary>
        public static string TargetDisplayName(string? targetName, float worldY) => targetName ?? "";
    }
}
