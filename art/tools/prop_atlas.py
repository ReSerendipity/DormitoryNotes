"""prop kit 共用 atlas 分区（S21：操场/校园道具）。

一张 2048²（prop_trim / prop_orm / prop_normal），2 行 × 4 列八区：
- wood      上 1：长椅座板/靠背板（中棕木）
- iron      上 2：长椅铁架/桶箍（深铁灰，MetalWear 兜底色）
- paint     上 3：垃圾桶桶身（墨绿漆）
- white     下 1：道闸抬杆白漆（与旧 LineWhite 同色系）
- concrete  下 2：道闸底座/旗杆基座（水泥灰）
- red       下 3：旗面/道闸红条（校园旗红）
- steel     下 4：旗杆绳/五金（冷灰钢）
- wood_dark 上 4：扶手深木（旧 BenchWood 压暗一档）

gen_prop_textures.py 与 build_prop.py 共用本模块，避免两处 rect 漂移。
"""
from __future__ import annotations

# (u0, v0, u1, v1)，UV 原点左下
ZONE = {
    # 上行
    "wood": (0.02, 0.52, 0.26, 0.98),
    "iron": (0.26, 0.52, 0.50, 0.98),
    "paint": (0.50, 0.52, 0.74, 0.98),
    "wood_dark": (0.74, 0.52, 0.98, 0.98),
    # 下行
    "white": (0.02, 0.02, 0.26, 0.48),
    "concrete": (0.26, 0.02, 0.50, 0.48),
    "red": (0.50, 0.02, 0.74, 0.48),
    "steel": (0.74, 0.02, 0.98, 0.48),
}

UV_MARGIN = 0.02


def map_zone(u: float, v: float, zone: str) -> tuple[float, float]:
    u0, v0, u1, v1 = ZONE[zone]
    m = UV_MARGIN
    return (
        u0 + m + max(0.0, min(1.0, u)) * (u1 - u0 - 2.0 * m),
        v0 + m + max(0.0, min(1.0, v)) * (v1 - v0 - 2.0 * m),
    )
