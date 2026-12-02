"""cls kit 共用 atlas 分区（S01 四区 + S02 两区 + S03 两区）。

atlas 始终为一张 2048²（cls_trim / cls_orm / cls_normal），
S02 由 2×2 扩成 2 行 × 3 列，S03 再扩成 2 行 × 4 列：
- 原 six 分区名与语义不变，仅重排 rect；
- S03 新增 lamp（灯罩/吊杆漆面）与 glow（匀光板暖白）两区。

gen_cls_textures.py 与 build_cls.py 共用本模块，避免两处 rect 漂移。
"""
from __future__ import annotations

# (u0, v0, u1, v1)，UV 原点左下
ZONE = {
    # 上行
    "wood": (0.02, 0.52, 0.26, 0.98),
    "steel": (0.26, 0.52, 0.50, 0.98),
    "darkwood": (0.50, 0.52, 0.74, 0.98),
    "lamp": (0.74, 0.52, 0.98, 0.98),
    # 下行
    "paint": (0.02, 0.02, 0.26, 0.48),
    "board": (0.26, 0.02, 0.50, 0.48),
    "label": (0.50, 0.02, 0.74, 0.48),
    "glow": (0.74, 0.02, 0.98, 0.48),
}

UV_MARGIN = 0.02


def map_zone(u: float, v: float, zone: str) -> tuple[float, float]:
    u0, v0, u1, v1 = ZONE[zone]
    m = UV_MARGIN
    return (
        u0 + m + max(0.0, min(1.0, u)) * (u1 - u0 - 2.0 * m),
        v0 + m + max(0.0, min(1.0, v)) * (v1 - v0 - 2.0 * m),
    )
