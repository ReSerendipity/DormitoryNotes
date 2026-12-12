namespace DormitoryNotes.UI
{
    /// <summary>HUD 左上/右上紧凑簇里可独立控制显隐策略的槽位。</summary>
    public enum HudFadeSlot
    {
        Time,
        Day,
        Period,
        Sanity,
        Stamina,
        Battery,
    }

    /// <summary>
    /// P11-2「按需显示」的划分口径（纯逻辑，双轨直测见 tests/HudFadeRulesTests.cs）。
    /// 口径：时刻/星期/时段是日程驱动玩法的主读数，常驻不参与淡出；
    /// 理智/体力/手电是次级读数，空闲时淡出、自身一变就淡回。
    /// 装配层（HudCanvasBuilder）必须从这里派生 targets/watch，不得另抄一份清单——
    /// 旧实现正是在装配处手写了「六项全淡出、只四项可唤回」，导致时刻与星期行
    /// 淡出后永远不会被自身变化唤回（八天人工通关补测 P1 缺陷）。
    /// </summary>
    public static class HudFadeRules
    {
        /// <summary>该槽位是否参与空闲淡出。</summary>
        public static bool IsIdleFadable(HudFadeSlot slot) =>
            slot is HudFadeSlot.Sanity or HudFadeSlot.Stamina or HudFadeSlot.Battery;

        /// <summary>该槽位是否常驻可读（不参与空闲淡出）。</summary>
        public static bool IsAlwaysVisible(HudFadeSlot slot) => !IsIdleFadable(slot);
    }
}
