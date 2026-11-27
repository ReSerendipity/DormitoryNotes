"""安卓真机帧距量尺：从 `atrace -t N gfx` 的文本 trace 里量渲染线程的真实出帧节奏。

用法：
  python tools/atrace_fps.py <trace.txt> [label]

原理：Vulkan 后端每画完一帧都会在 RenderThread（线程名 `VkThread-<pid>`）打一条
`queueBuffer`，同一帧常连排两条（间隔 <2ms）。先按 2ms 聚类合成一帧，再对相邻帧
求间隔，给出 fps / 中位数 / p95 / >20ms 与 >33ms 占比。这样量的是 Godot 自己的产帧，
不受 SurfaceFlinger BLAST 层不提供 `--latency` 历史的影响（本机就是这么量不到的）。
"""
import re
import statistics
import sys


def main() -> None:
    if len(sys.argv) < 2:
        print(__doc__)
        return
    path = sys.argv[1]
    label = sys.argv[2] if len(sys.argv) > 2 else path
    ts = []
    for line in open(path, errors="ignore"):
        if "VkThread" in line and "queueBuffer" in line:
            m = re.search(r"\s(\d+\.\d+): tracing_mark_write", line)
            if m:
                ts.append(float(m.group(1)))
    ts.sort()
    frames = []
    for t in ts:
        if not frames or t - frames[-1] > 0.002:
            frames.append(t)
    if len(frames) < 10:
        print(f"{label}: frames={len(frames)} 太少，trace 没抓到渲染线程")
        return
    span = frames[-1] - frames[0]
    d = sorted((b - a) * 1000 for a, b in zip(frames, frames[1:]))
    n = len(d)
    print(f"{label}: frames={len(frames)} span={span:.2f}s fps={len(frames) / span:.1f} "
          f"median={statistics.median(d):.2f}ms p95={d[int(n * 0.95)]:.2f}ms max={d[-1]:.2f}ms "
          f">20ms={100 * sum(1 for x in d if x > 20) / n:.1f}% >33ms={100 * sum(1 for x in d if x > 33) / n:.1f}%")


if __name__ == "__main__":
    main()
