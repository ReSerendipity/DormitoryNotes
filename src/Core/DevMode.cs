using Godot;

namespace DormitoryNotes.Core;

/// <summary>
/// 开发态判定（2026-12-12 审查收口；2026-12-18 拆分收口）：自检、审计、截图取证、
/// QA 全旅程这些入口只允许在编辑器/调试构建里跑，release 包不认任何 dev 参数。
///
/// 发布边界：dev 工具代码本身已拆到独立 DevTools 程序集（devtools/），
/// 不编进主游戏 DLL、不进导出包；主程序集只留 <see cref="DevToolLoader"/> 反射入口，
/// 且只在 <see cref="Enabled"/> 为 true 时才尝试加载。
/// </summary>
public static class DevMode
{
    /// <summary>编辑器构建或调试构建。导出 release 模板时为 false。</summary>
    public static bool Enabled => OS.IsDebugBuild() || OS.HasFeature("editor");
}
