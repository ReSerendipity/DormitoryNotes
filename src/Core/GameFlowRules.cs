namespace DormitoryNotes.Core
{
    /// <summary>
    /// 玩家侧流程的纯逻辑判据（SYS-02）。抽出来是为了让「运行态才吃输入 / 只有 Playing 显示 HUD /
    /// Paused 才显示暂停面板」三条语义可以在 EditMode 直接断言，而不是只能靠 Play 观察。
    ///
    /// 暂停语义（SYS-02 决策②）：PauseMenu 打开 ⇔ CurrentState=Paused。下游冻结不新增开关——
    /// 现有各系统（源仓 Unity 版：TimeManager / PlayerController / InteractionSystem / Flashlight /
    /// PlayerStats / DelusionSystem / MonsterAI / EnvironmentManager / DarknessDrain）
    /// 都已在非 Playing 时自行让路，故这里只做判定，不改任何系统的 Update 顺序，也不碰时间缩放。
    /// </summary>
    public static class GameFlowRules
    {
        /// <summary>只有可玩态接受玩家输入（移动/视角/交互/手电等现有系统共用此判据）。</summary>
        public static bool PlayerInputEnabled(GameState state)
        {
            return state == GameState.Playing;
        }

        /// <summary>HUD 只在可玩态显示；主菜单/暂停/对话下隐藏，避免压在覆盖面板之上。</summary>
        public static bool HudVisible(GameState state)
        {
            return state == GameState.Playing;
        }

        /// <summary>暂停面板只在 Paused 显示。</summary>
        public static bool PausePanelVisible(GameState state)
        {
            return state == GameState.Paused;
        }
    }
}
