using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;
using Godot;

namespace DormitoryNotes.Core;

/// <summary>
/// 发布边界（2026-12-18）：运行期程序集不引用 DevTools；只有 dev 入口需要时
/// 才按名加载同目录的 DormitoryNotesDevTools.dll 并反射调用 DevToolsEntry。
/// 发布导出不含该 DLL，<see cref="DevMode.Enabled"/> 为 false 时本类也不会被调用。
/// </summary>
internal static class DevToolLoader
{
    private const string DevToolsAssembly = "DormitoryNotesDevTools";
    private const string DevToolsEntryType = "DormitoryNotes.Spike.DevToolsEntry";

    private static bool _entryResolved;
    private static Type? _entryType;

    internal static bool TryDispatchHeadless(Node host, Action mountRuntimeSystems, string[] args)
    {
        return Invoke("DispatchHeadless", host, mountRuntimeSystems, args);
    }

    internal static bool TryDispatchGui(Node host, Action mountRuntimeSystems, string[] args)
    {
        // 普通 GUI 启动（无 dev 参数）不加载工具程序集，避免把 dev 代码带进正常路径。
        if (args.Length == 0)
            return false;
        return Invoke("DispatchGui", host, mountRuntimeSystems, args);
    }

    private static bool Invoke(string methodName, Node host, Action mountRuntimeSystems, string[] args)
    {
        Type? entry = ResolveEntry();
        if (entry == null)
        {
            GD.PushWarning("[Dev] 未找到 DevTools 程序集；请先构建 devtools/DormitoryNotesDevTools.csproj");
            return false;
        }

        try
        {
            MethodInfo? method = entry.GetMethod(methodName,
                BindingFlags.Public | BindingFlags.Static);
            if (method == null)
            {
                GD.PushWarning($"[Dev] DevTools 入口缺少 {methodName}");
                return false;
            }

            return method.Invoke(null, new object?[] { host, mountRuntimeSystems, args }) is true;
        }
        catch (TargetInvocationException e)
        {
            GD.PrintErr("[Dev] DevTools 入口异常：" + (e.InnerException ?? e));
            return false;
        }
        catch (Exception e)
        {
            GD.PrintErr("[Dev] DevTools 入口调用失败：" + e);
            return false;
        }
    }

    private static Type? ResolveEntry()
    {
        if (_entryResolved)
            return _entryType;

        _entryResolved = true;
        try
        {
            Assembly? assembly = LoadDevToolsAssembly();
            _entryType = assembly?.GetType(DevToolsEntryType, throwOnError: false);
        }
        catch (Exception e)
        {
            GD.PushWarning("[Dev] 加载 DevTools 失败：" + e.Message);
        }

        return _entryType;
    }

    private static Assembly? LoadDevToolsAssembly()
    {
        string dllName = DevToolsAssembly + ".dll";
        var candidates = new List<string>();
        string asmLocation = typeof(DevToolLoader).Assembly.Location;
        if (!string.IsNullOrEmpty(asmLocation))
            candidates.Add(Path.Combine(Path.GetDirectoryName(asmLocation) ?? ".", dllName));
        candidates.Add(Path.Combine(AppContext.BaseDirectory, dllName));

        // Godot 以字节流/自定义 ALC 加载主程序集时 Assembly.Location 可能为空：
        // 开发态工程根可经 res:// 定位（导出包无 devtools，也无 dev 入口）。
        string projectRoot = ProjectSettings.GlobalizePath("res://");
        if (!string.IsNullOrEmpty(projectRoot))
        {
            candidates.Add(Path.Combine(projectRoot, ".godot", "mono", "temp", "bin", "Debug", dllName));
            candidates.Add(Path.Combine(projectRoot, ".godot", "mono", "temp", "bin", "ExportDebug", dllName));
        }

        string seen = string.Empty;
        foreach (string candidate in candidates)
        {
            string full = Path.GetFullPath(candidate);
            if (seen == full)
                continue;
            seen = full;
            if (File.Exists(full))
            {
                // 必须装进主程序集同一个 ALC：否则 GodotSharp 会被解析成 bin 下另一份拷贝，
                // Godot.Node 类型身份不一致，反射调用会报 cannot be converted。
                AssemblyLoadContext? alc = AssemblyLoadContext.GetLoadContext(typeof(DevToolLoader).Assembly);
                return alc != null ? alc.LoadFromAssemblyPath(full) : Assembly.LoadFrom(full);
            }
        }

        // 最后再试默认加载上下文（deps.json / 插件目录）。
        try
        {
            return Assembly.Load(new AssemblyName(DevToolsAssembly));
        }
        catch (Exception e)
        {
            throw new FileNotFoundException(
                $"找不到 {dllName}（候选：{string.Join("; ", candidates)}）", e);
        }
    }
}
