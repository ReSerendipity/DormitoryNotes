using System;
using System.Linq;
using Godot;

namespace DormitoryNotes.Spike;

/// <summary>
/// DevTools 程序集入口（2026-12-18 发布边界拆分）。主程序集只保留运行期游戏，
/// 通过 <see cref="DormitoryNotes.Core.DevToolLoader"/> 反射调用这里的静态分发器；
/// 发布导出既不带本程序集，也不含任何 Shot/SelfTest/Audit 代码。
///
/// 参数口径与原 CampusSpike._Ready 的 if/else 链逐条一致：headless 分支只跑
/// QA 全旅程 / 场景审计 / S11 探针 / 默认 SPIKE+P1A；GUI 分支只认截图门控参数。
/// </summary>
public static class DevToolsEntry
{
    /// <summary>headless（--headless --path . -- ...）的 dev 入口分发。</summary>
    public static bool DispatchHeadless(Node host, Action mountRuntimeSystems, string[] args)
    {
        if (args.Contains(QaFullJourney.RequestArg))
        {
            // 临时 QA 全旅程：真实运行栈 + 引擎辅助传送/推钟/对话直驱。
            // 与 SpikeSelfTest/P1aSelfTest/Audit 互斥，避免共用 EventBus 和单例。
            mountRuntimeSystems();
            host.AddChild(new QaFullJourney { Name = "QaFullJourney" });
        }
        else if (Audit.SceneWiringAudit.IsRequested())
        {
            // P3 审计链（批 1）：独立入口，不跑 P1a/SPIKE 自检，避免共用单例互扰；
            // 装运行栈（与 GUI 同一 MountRuntimeSystems），审计对真接线判真伪
            mountRuntimeSystems();
            host.AddChild(new Audit.SceneWiringAudit { Name = "SceneWiringAudit" });
        }
        else if (S11Probe.IsRequested())
        {
            host.AddChild(new S11Probe { Name = "S11Probe" });
        }
        else
        {
            host.AddChild(new SpikeSelfTest());
            host.AddChild(new P1aSelfTest()); // P1a 纯逻辑断言（EventBus/TimeRules），全过打 P1A_PASS
        }

        return true;
    }

    /// <summary>GUI dev 截图/取证入口分发；无匹配参数返回 false（调用方装正式运行栈）。</summary>
    public static bool DispatchGui(Node host, Action mountRuntimeSystems, string[] args)
    {
        if (UiPanelsShot.IsRequested())
        {
            host.AddChild(new UiPanelsShot());
        }
        else if (RelayoutBeforeShot.IsRequested())
        {
            // P0-3（2026-12-30）：校园重排前现状对照 6 机位只读取证（--relayout-before-shot，dev-only，窗口模式）
            host.AddChild(new RelayoutBeforeShot());
        }
        else if (Dd3dProbeShot.IsRequested())
        {
            // EXT-01（2026-12-27）：Debug Draw 3D 接入取证（--dd3d-shot，dev-only，窗口模式）
            host.AddChild(new Dd3dProbeShot());
        }
        else if (Dd3dDebugOverlay.IsRequested())
        {
            // EXT-01（2026-12-27）：Debug Draw 3D 常规调试叠加（--dd3d-debug / --dd3d-debug-shot，dev-only，窗口模式）
            // 挂真实运行栈（P3GuiEvidence 同款先例），画玩家胶囊 / 交互射线与目标 / 走点路线 / 语义区线框
            mountRuntimeSystems();
            host.AddChild(new Dd3dDebugOverlay { Name = "Dd3dDebugOverlay" });
        }
        else if (GamepadPromptShot.IsRequested())
        {
            // EXT-01（2026-12-27）：运行期手柄提示取证（--gp-shot，dev-only，窗口模式）
            host.AddChild(new GamepadPromptShot());
        }
        else if (HeroQualityShot.IsRequested())
        {
            // HQ-11 主角近景/背包/全身固定机位证据（--hero-closeup-shot 门控，dev-only）
            host.AddChild(new HeroQualityShot());
        }
        else if (P1eHudScreenshot.IsRequested())
        {
            // P1e 第 12 批：HUD 渲染验证模式（--p1e-shot 用户参数门控；
            // 默认路径零变化，spike 既有行为不动）
            host.AddChild(new P1eHudScreenshot());
        }
        else if (P1fLightingScreenshot.IsRequested())
        {
            // P1f 第 20 批：昼夜光照渲染写回四时段实拍（--p1f-shot 门控，同款先例）
            host.AddChild(new P1fLightingScreenshot());
        }
        else if (P9VisualScreenshot.IsRequested())
        {
            // P9-A 视觉验收固定机位 V1–V5（--p9-shot 门控，dev-only）
            host.AddChild(new P9VisualScreenshot());
        }
        else if (P1gClassroomShot.IsRequested())
        {
            // M7CG 教室样板间五机位（--p1g-shot 门控，dev-only；同 --p9-shot 自装最小运行栈）
            host.AddChild(new P1gClassroomShot());
        }
        else if (P1tTeachShot.IsRequested())
        {
            // S10 教学楼外壳 B + 集成取证三机位（--p1t-teach 门控，dev-only；同款最小运行栈）
            host.AddChild(new P1tTeachShot());
        }
        else if (P1tTeachS11Shot.IsRequested())
        {
            // S11 立面窗阵 + 装饰验收四机位（--p1t-teach-s11 门控，dev-only）
            host.AddChild(new P1tTeachS11Shot());
        }
        else if (P1dDormShot.IsRequested())
        {
            host.AddChild(new P1dDormShot());
        }
        else if (Art01Shot.IsRequested())
        {
            host.AddChild(new Art01Shot());
        }
        else if (Ctl01PillarProbe.IsRequested())
        {
            host.AddChild(new Ctl01PillarProbe());
        }
        else if (T1CameraProbe.IsRequested())
        {
            host.AddChild(new T1CameraProbe());
        }
        else if (StairWalkProbe.IsRequested())
        {
            host.AddChild(new StairWalkProbe());
        }
        else if (Ctl02FrameStrip.IsRequested())
        {
            host.AddChild(new Ctl02FrameStrip());
        }
        else if (Dlg03Shot.IsRequested())
        {
            host.AddChild(new Dlg03Shot());
        }
        else if (P1hHallShot.IsRequested())
        {
            host.AddChild(new P1hHallShot());
        }
        else if (P1iUniformShot.IsRequested())
        {
            host.AddChild(new P1iUniformShot());
        }
        else if (P1LibShot.IsRequested())
        {
            host.AddChild(new P1LibShot());
        }
        else if (P1SiteShot.IsRequested())
        {
            host.AddChild(new P1SiteShot());
        }
        else if (S21PropShot.IsRequested())
        {
            host.AddChild(new S21PropShot());
        }
        else if (S22DormShot.IsRequested())
        {
            host.AddChild(new S22DormShot());
        }
        else if (ParityBaselineShot.IsRequested())
        {
            host.AddChild(new ParityBaselineShot());
        }
        else if (P22GateShot.IsRequested())
        {
            host.AddChild(new P22GateShot());
        }
        else if (P23ClassroomShot.IsRequested())
        {
            // P2-3（2026-12-31 校园重排）：汇文楼 1F 教室样板间两联取证（--p23-shot，dev-only 窗口模式）
            host.AddChild(new P23ClassroomShot());
        }
        else if (P24DormShot.IsRequested())
        {
            // P2-4（2026-12-31 校园重排）：光明院（可进入宿舍）新薄壳两联取证（--p24-shot，dev-only 窗口模式）
            host.AddChild(new P24DormShot());
        }
        else if (P24RDormShot.IsRequested())
        {
            // P2-4R（2026-12-31）：光明院方案 A 修订（楼梯贴北墙 + 南带）两联取证（--p24r-shot，dev-only 窗口模式）
            host.AddChild(new P24RDormShot());
        }
        else if (P25DormShot.IsRequested())
        {
            // P2-5（2027-01-01）：光明院 203 房与水房新址（5.235×1.92）两联取证（--p25-shot，dev-only 窗口模式）
            host.AddChild(new P25DormShot());
        }
        else if (P26CanteenShot.IsRequested())
        {
            // P2-6（2027-01-01）：服务大楼（食堂按图放大）西南体量 + 1F 室内两联取证（--p26-shot，dev-only 窗口模式）
            host.AddChild(new P26CanteenShot());
        }
        else if (P31RoadShot.IsRequested())
        {
            // P3-1（2027-01-01）：主路网 + 标线取证（--p31-road-shot，dev-only 窗口模式）
            host.AddChild(new P31RoadShot());
        }
        else if (P10LightingShot.IsRequested())
        {
            host.AddChild(new P10LightingShot());
        }
        else if (P11HudFadeShot.IsRequested())
        {
            host.AddChild(new P11HudFadeShot());
        }
        else if (P11NightShot.IsRequested())
        {
            host.AddChild(new P11NightShot());
        }
        else if (P11TimeMatrixShot.IsRequested())
        {
            host.AddChild(new P11TimeMatrixShot());
        }
        else if (P2SceneScreenshot.IsRequested())
        {
            host.AddChild(new P2SceneScreenshot());
        }
        else if (P2GeometryScreenshot.IsRequested())
        {
            host.AddChild(new P2GeometryScreenshot());
        }
        else if (P2ScenePropsScreenshot.IsRequested())
        {
            host.AddChild(new P2ScenePropsScreenshot());
        }
        else if (P3GuiEvidence.IsRequested())
        {
            // 第三轮 GUI 证据链：完整运行栈 + 真实输入路径（--p3-evidence 门控）
            mountRuntimeSystems();
            host.AddChild(new P3GuiEvidence { Name = "P3GuiEvidence" });
        }
        else
        {
            return false;
        }

        return true;
    }
}
