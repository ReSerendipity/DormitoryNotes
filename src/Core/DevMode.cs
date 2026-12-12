using Godot;

namespace DormitoryNotes.Core;

/// <summary>
/// 开发态判定（2026-12-12 审查收口）：自检、审计、截图取证、QA 全旅程这些入口
/// 只允许在编辑器/调试构建里跑。此前 <c>--p1e-shot</c> 等分支没有 debug 门控，
/// release 包只要带对参数就会进 dev 分支，把"发布包=游戏"这条边界破坏掉。
///
/// 注意边界：本类只保证"不可达"，不把代码移出程序集——C# 是整程序集编译，
/// 真正剔除需要独立 csproj/程序集（见 reports/review-2026-12-12.md 待办）。
/// </summary>
public static class DevMode
{
    /// <summary>编辑器构建或调试构建。导出 release 模板时为 false。</summary>
    public static bool Enabled => OS.IsDebugBuild() || OS.HasFeature("editor");
}
