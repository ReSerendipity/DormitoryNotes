using Godot;
using DormitoryNotes.Core;

namespace DormitoryNotes.NPC;

/// <summary>
/// P1-1：近景 LOD（CrowdLod / NpcRiggedLod）共用的视点解析。
/// 优先取当前主相机位置——正常游玩就是玩家第一人称相机（与旧口径等价），
/// 截图/取证/对话运镜时是取景相机（--p2w-shot 的 P2wShotCamera 等），
/// 让「画面里谁离镜头近」与「谁显示近档」一致；无相机（headless 分支、单测）再退回玩家锚。
/// </summary>
internal static class LodViewEye
{
    public static bool TryResolve(out Vector3 eye)
    {
        if (Engine.GetMainLoop() is SceneTree tree)
        {
            Camera3D? cam = tree.Root?.GetCamera3D();
            if (cam != null)
            {
                eye = cam.GlobalPosition;
                return true;
            }
        }

        Node3D? player = SpawnAnchors.ResolvePlayerTransform();
        if (player != null)
        {
            eye = player.GlobalPosition;
            return true;
        }

        eye = Vector3.Zero;
        return false;
    }
}