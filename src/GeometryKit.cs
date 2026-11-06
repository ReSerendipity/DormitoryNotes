using Godot;
using System.Collections.Generic;

namespace DormitoryNotes.Spike;

/// <summary>
/// 纯色基元工厂 —— Unity 仓 GeometryKit 的 Godot spike 移植子集。
/// 语义保留：Solid(name,color) 按名复用（单一真源）、基元即建即用、米制尺寸。
/// 非目标：BoxUV 贴图族、Textured 变体（候 P1 正式移植）。
/// </summary>
public static class GeometryKit
{
    private static readonly Dictionary<string, StandardMaterial3D> SolidCache = new();

    /// <summary>按名复用的纯色材质（对应 Unity 仓 GeometryKit.Solid 单一真源语义）。</summary>
    public static StandardMaterial3D Solid(string name, Color color)
    {
        if (SolidCache.TryGetValue(name, out var cached))
        {
            return cached;
        }

        var mat = new StandardMaterial3D { AlbedoColor = color };
        SolidCache[name] = mat;
        return mat;
    }

    /// <summary>
    /// 缓存内的双面材质变体：由源材质复制**一次**后按名入缓存，之后所有调用返回同一实例
    /// （不是逐实例克隆；凹壳/内壁可见件与 AUD-541「静态几何共享材质」判据同口径）。
    /// </summary>
    public static StandardMaterial3D DoubleSided(string name, StandardMaterial3D source)
    {
        if (SolidCache.TryGetValue(name, out var cached))
        {
            return cached;
        }

        var mat = (StandardMaterial3D)source.Duplicate();
        mat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        SolidCache[name] = mat;
        return mat;
    }

    /// <summary>
    /// 是否为 SolidCache 中的共享实例（AUD-541 判据：静态几何不得挂逐实例材质克隆）。
    /// 按引用相等判断；Duplicate() 出来的副本即便字段全同也返回 false。
    /// </summary>
    public static bool IsSharedMaterial(Material? mat)
    {
        if (mat == null)
        {
            return false;
        }

        foreach (var cached in SolidCache.Values)
        {
            if (cached == mat)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>发光材质（对应 Unity 仓 _EmissionColor/_EMISSION 语义，LampGlow 族）。</summary>
    public static StandardMaterial3D Glow(string name, Color color, float energy = 1.0f)
    {
        if (SolidCache.TryGetValue(name, out var cached))
        {
            return cached;
        }

        var mat = new StandardMaterial3D
        {
            AlbedoColor = color,
            EmissionEnabled = true,
            Emission = color,
            EmissionEnergyMultiplier = energy,
        };
        SolidCache[name] = mat;
        return mat;
    }

    /// <summary>纯色盒基元（对应 GeometryKit.Box）。size=全尺寸（米制）。</summary>
    public static MeshInstance3D Box(string name, Vector3 size, Vector3 pos, StandardMaterial3D mat)
    {
        var mesh = new BoxMesh { Size = size };
        return Place(name, mesh, pos, mat);
    }

    /// <summary>纯色柱基元（对应 GeometryKit.Cylinder）。height=全高，diameter=直径。</summary>
    public static MeshInstance3D Cylinder(string name, float height, float diameter, Vector3 pos, StandardMaterial3D mat)
    {
        var mesh = new CylinderMesh { Height = height, TopRadius = diameter / 2f, BottomRadius = diameter / 2f };
        return Place(name, mesh, pos, mat);
    }

    /// <summary>与网格同尺寸的静态碰撞体（程序化建筑的碰撞随建随挂）。</summary>
    public static StaticBody3D StaticBox(string name, Vector3 size, Vector3 pos)
    {
        var body = new StaticBody3D { Name = name, Position = pos };
        var shape = new CollisionShape3D { Shape = new BoxShape3D { Size = size } };
        body.AddChild(shape);
        return body;
    }

    private static MeshInstance3D Place(string name, Mesh mesh, Vector3 pos, StandardMaterial3D mat)
    {
        var mi = new MeshInstance3D { Name = name, Mesh = mesh, Position = pos };
        if (mat != null)
        {
            mi.MaterialOverride = mat;
        }

        return mi;
    }
}
