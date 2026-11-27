"""安卓真机帧距量尺：从 `atrace -t N gfx` 的文本 trace 里量渲染线程的真实出帧节奏。

用法：
  python tools/atrace_fps.py <trace.txt> [label]

原理与坑（2026-11-27 M7CB 修正）：
  Vulkan 后端一帧里会打**两条** `queueBuffer` 标记（`B|pid|queueBuffer` 的嵌套段，
  间隔十几到几十微秒都见过），而**一次真正提交**只对应一条 `QueuePresentKHR`。
  早期版本按 2ms 聚类去合并 queueBuffer，结果把「5.5ms + 11.1ms」这种成对间隔
  当成两帧，fps 直接翻倍——本机（RMX5010）就是这么把 60fps 读成 118–120fps 的。

  现在优先数 `QueuePresentKHR`（1 帧 1 条，最可信）；trace 里没有这个标记
  （旧 trace 或别家引擎）才退回 queueBuffer + 2ms 聚类，并打印 `[fallback]` 提醒。

输出：fps / 中位 / p95 / max / >20ms / >33ms 占比。
这样量的是 Godot 自己的产帧，不受 SurfaceFlinger BLAST 层不提供 `--latency` 历史的影响。
"""
import re
import statistics
import sys


def _stats(label: str, ts: list[float], source: str) -> None:
    ts.sort()
    if len(ts) < 10:
        print(f"{label}: frames={len(ts)} 太少，trace 没抓到渲染线程")
        return
    span = ts[-1] - ts[0]
    d = sorted((b - a) * 1000 for a, b in zip(ts, ts[1:]))
    n = len(d)
    print(f"{label}: frames={len(ts)} span={span:.2f}s fps={len(ts) / span:.1f} "
          f"median={statistics.median(d):.2f}ms p95={d[int(n * 0.95)]:.2f}ms max={d[-1]:.2f}ms "
          f">20ms={100 * sum(1 for x in d if x > 20) / n:.1f}% >33ms={100 * sum(1 for x in d if x > 33) / n:.1f}% "
          f"[{source}]")


def main() -> None:
    if len(sys.argv) < 2:
        print(__doc__)
        return
    path = sys.argv[1]
    label = sys.argv[2] if len(sys.argv) > 2 else path

    presents: list[float] = []
    buffers: list[float] = []
    for line in open(path, errors="ignore"):
        m = re.search(r"\s(\d+\.\d+): tracing_mark_write: B\|\d+\|(\w+)", line)
        if not m:
            continue
        t = float(m.group(1))
        if m.group(2) == "QueuePresentKHR":
            presents.append(t)
        elif m.group(2) == "queueBuffer" and "VkThread" in line:
            buffers.append(t)

    if len(presents) >= 10:
        _stats(label, presents, "QueuePresentKHR")
        return

    # 旧 trace 兜底：queueBuffer 聚类（会翻倍，仅作相对比较）
    frames: list[float] = []
    for t in sorted(buffers):
        if not frames or t - frames[-1] > 0.002:
            frames.append(t)
    _stats(label, frames, "fallback queueBuffer×2 口径，仅可相对比较")


if __name__ == "__main__":
    main()
