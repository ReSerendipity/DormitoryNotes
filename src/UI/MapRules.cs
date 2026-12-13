namespace DormitoryNotes.UI
{
    /// <summary>
    /// 地图目标标记的纯逻辑口径（双轨直测见 tests/MapTargetMarkerTests.cs）。
    /// </summary>
    public static class MapRules
    {
        /// <summary>俯视地图按 x/z 投影，y 超过此值即视为在二层，文案补 (2F) 标注。</summary>
        public const float UpperFloorMinY = 2.0f;

        /// <summary>标记文案。地图是 x/z 俯视，楼层信息只能靠文案补——
        /// 203 床位实际在宿舍 2 层（y≈3.05），不标注就会被读成一层平面上的点。</summary>
        public static string TargetDisplayName(string? targetName, float worldY)
        {
            string baseName = string.IsNullOrEmpty(targetName) ? "目标" : targetName!;
            return worldY >= UpperFloorMinY ? baseName + "(2F)" : baseName;
        }
    }
}
