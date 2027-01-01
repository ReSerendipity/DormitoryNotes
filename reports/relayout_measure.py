# -*- coding: utf-8 -*-
"""
P1-1 按北校区图量取 —— 像素量取 / 比例尺换算 / 叠图核对 脚本（可复现）

用法（在仓库根目录执行）：
    python reports/relayout_measure.py            # 打印全部量取结果 + §2.4 核对 + 与草案差异 + 叠图
    python reports/relayout_measure.py --no-png   # 只算不画

图源：reports/relayout-map-src-2026-12-30.png（北校区平面示意图彩图，JPEG 993x571）
坐标约定：
    像素 (px, py)：连续边界坐标，像素列 i 占 [i, i+1)，行 j 占 [j, j+1)；
                  量取出的闭区间像素 [x0,x1] 转为连续边界 [x0, x1+1)，中心=(x0+x1+1)/2。
    世界 (x, z)：x 向东（像素 x 向右）为正，z 向南（像素 y 向下）为正；单位 m。
    比例尺：以汇文楼（主教学楼）东西向 24.0 m 为标尺。
    原点：田径场（含 100m 直道外沿）外接矩形中心 = 世界 (0, 20)，沿用计划 §2.3 草案的田径场中心口径。
    换算：x = (px - OX) * S ；z = 20 + (py - OY) * S ；S = 24.0 / 汇文楼像素宽。
"""
import os
import sys
import json
import math
import hashlib
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "reports", "relayout-map-src-2026-12-30.png")
OVERLAY = os.path.join(ROOT, "reports", "relayout-coordinates-overlay-2026-12-30.png")

# ---------------------------------------------------------------------------
# 1. 比例尺（以图源实测复核，不依赖硬编码）
# ---------------------------------------------------------------------------
HUIWEN_M = 24.0                 # 计划口径：主教学楼（汇文楼）东西向 24 m
HUIWEN_L_MEAS = 610.88          # 汇文楼左缘（像素连续坐标，行 361..375 阈值法均值）
HUIWEN_R_MEAS = 734.52          # 汇文楼右缘
TENG_L_MEAS, TENG_R_MEAS = 343.11, 466.71    # 腾文楼（复核）
HONG_L_MEAS, HONG_R_MEAS = 475.58, 601.41    # 鸿文楼（复核）


def verify_scale_from_image():
    """用与人工量取相同的阈值法从图源重新求汇文楼左右缘，核对写死值没有漂移。"""
    im = Image.open(SRC).convert("RGB")
    if im.size != (993, 571):
        raise SystemExit("图源尺寸变了：%s（应为 993x571）" % (im.size,))
    px = im.load()

    def m(x, y):
        r, g, b = px[x, y]
        return r - b

    def left_edge(y, x0, x1, thr=45):
        for x in range(x0, x1):
            if m(x, y) > thr and m(x + 1, y) > thr and m(x - 1, y) <= thr:
                return (x - 1) + (thr - m(x - 1, y)) / (m(x, y) - m(x - 1, y))
        return None

    def right_edge(y, x0, x1, thr=45):
        xe = None
        for x in range(x0, x1):
            if m(x, y) > thr:
                xe = x
        return xe + (m(xe, y) - thr) / (m(xe, y) - m(xe + 1, y))

    ls, rs = [], []
    for y in range(361, 376):
        ls.append(left_edge(y, 604, 640))
        rs.append(right_edge(y, 720, 750))
    l = sum(ls) / len(ls)
    r = sum(rs) / len(rs)
    return l, r


# ---------------------------------------------------------------------------
# 2. 换算
# ---------------------------------------------------------------------------
HUIWEN_PX = HUIWEN_R_MEAS - HUIWEN_L_MEAS          # 123.64 px
S = HUIWEN_M / HUIWEN_PX                            # m / px
OX, OY = 561.0, 458.0                               # 田径场外接矩形中心（像素）
ORIGIN_W = (0.0, 20.0)                              # 田径场中心（世界）


def X(px):
    return (px - OX) * S


def Z(py):
    return ORIGIN_W[1] + (py - OY) * S


def to_world(px, py):
    return (round(X(px), 2), round(Z(py), 2))


def rect_world(r):
    """r=(x0,x1,y0,y1) 连续像素边界 -> dict(center, size, aabb) 世界坐标（保留 2 位；aabb 不四舍五入前先算）"""
    x0, x1, y0, y1 = r
    wx0, wx1 = X(x0), X(x1)
    wz0, wz1 = Z(y0), Z(y1)
    return {
        "px": r,
        "px_c": ((x0 + x1) / 2.0, (y0 + y1) / 2.0),
        "px_w": x1 - x0,
        "px_h": y1 - y0,
        "c": (round((wx0 + wx1) / 2.0, 2), round((wz0 + wz1) / 2.0, 2)),
        "size": (round(wx1 - wx0, 2), round(wz1 - wz0, 2)),
        "x": (round(wx0, 2), round(wx1, 2)),
        "z": (round(wz0, 2), round(wz1, 2)),
    }


# ---------------------------------------------------------------------------
# 3. 全部量取要素（像素值均注明量取依据；连续边界坐标）
# ---------------------------------------------------------------------------
# 3.1 建筑（桃色填充块，#=桃色阈值分割 + 逐行/逐列人工复核）
#     rect=(x0,x1,y0,y1) 连续边界；三栋教学楼 x 用亚像素阈值边，其余用闭区间像素+1
BUILDINGS = [
    # name, rect, height_note, shape_note
    ("汇文楼",   (HUIWEN_L_MEAS, HUIWEN_R_MEAS, 357.0, 378.8), "16.2 m（沿用 TeachingBuilding 现状值；核对：图上无高度标注，按先例沿用 16.2）", "标尺：东西向 123.64 px = 24.00 m；南缘被树冠图标压 0~0.5 px，深度 ±0.1 m"),
    ("鸿文楼",   (HONG_L_MEAS, HONG_R_MEAS, 356.8, 379.0),     "沿用 Teaching2 现有资产高度（图上无高度标注；P1 只冻结平面）", "东西向 125.82 px = 24.42 m；bbox 不含其南侧「心理咨询室」桃色气泡(y380..393)"),
    ("腾文楼",   (TENG_L_MEAS, TENG_R_MEAS, 357.0, 378.8),     "沿用 Teaching3 现有资产高度（图上无高度标注）", "东西向 123.60 px = 23.99 m（与汇文楼同宽，复核标尺）"),
    ("图书馆",   (349.0, 456.0, 289.0, 324.0), "沿用 Library 现有资产高度（图上无高度标注；P1 不冻结高度）", "L 形：主条 [349,456]×[289,312]（20.77×4.46）；南侧门廊台阶 [423,456]×[312,324]"),
    ("厚德楼",   (461.0, 614.0, 285.0, 307.0), "计划 P4-2 示意 16 m（图上无高度标注，P1 不定）", "矩形；南缘树列自 y308 起"),
    ("尚德楼",   (277.0, 338.0, 271.0, 290.0), "计划 P4-2 未给高（图上无标注）", "矩形"),
    ("思德楼",   (305.0, 475.0, 199.0, 220.0), "计划 P4-2 示意 24×12×16（图上无标注）", "矩形；图上被红框(x≈302..481,y≈193..225)标注，红框不计入占地"),
    ("知行楼",   (478.0, 608.0, 199.0, 227.0), "计划 P4-2 示意 12 m（图上无标注）", "缺角形：左段 x[478,512] 到 y218，右段 x[512,608] 到 y227"),
    ("敏行楼",   (68.0, 174.0, 388.0, 416.0),  "计划 P4-3 示意 15 m（图上无标注）", "矩形"),
    ("智华楼",   (42.0, 174.0, 440.0, 469.0),  "计划 P4-3 示意 18 m（图上无标注）", "矩形"),
    ("体育馆",   (198.0, 327.0, 469.0, 494.0), "计划 P4-3 示意 10 m（图上无标注）", "与报告厅为同一桃色块 [198,327]×[469,519]，按文字中线 y=494 上下二分"),
    ("报告厅",   (198.0, 327.0, 494.0, 519.0), "计划 P4-3 示意 8 m（图上无标注）", "同上，下半块"),
    ("服务大楼", (856.0, 932.0, 242.0, 304.0), "计划 P2-6 草案 2 层 8 m（图无层数标注）", "L 形：上横条 [856,932]×[242,272]（14.75×5.83）+ 西竖腿 [856,892]×[272,304]（6.99×6.21）"),
    ("光明院",   (699.0, 826.0, 171.0, 184.0), "沿用 DormitoryBuilding 现状 12 m / 4 层（D7）", "东西长条 127×13 px"),
    ("前进院",   (699.0, 826.0, 97.0, 109.0),  "计划 P4-4 示意 10 m", "东西长条 127×12 px"),
    ("向阳院 1", (304.0, 475.0, 167.0, 188.0), "计划 P4-4 共用 kit 约 10 m", "东西长条 171×21 px"),
    ("向阳院 2", (503.0, 673.0, 167.0, 188.0), "计划 P4-4 共用 kit 约 10 m", "东西长条 170×21 px"),
    ("红专院 2", (187.0, 276.0, 181.0, 202.0), "计划 P4-4 共用 kit 约 10 m", "东西长条 89×21 px"),
    ("红专院 1", (187.0, 268.0, 246.0, 272.0), "计划 P4-4 共用 kit 约 10 m", "主条 [187,268]×[246,266] + 底部左右两脚 (x187..201、x255..267 伸到 y272)，中段内凹"),
    ("人才楼（北）", (80.0, 170.0, 181.0, 202.0), "计划 P4-4 约 16×8×10", "东西长条 90×21 px"),
    ("人才楼（南）", (80.0, 170.0, 216.0, 237.0), "计划 P4-4 约 16×8×10", "东西长条 90×21 px"),
]

# 3.2 场地 / 景观 / 水体（rect）
RECTS = [
    # key, name, rect, category, note
    ("track",   "田径场（含直道外沿）", (363.0, 759.0, 393.0, 523.0), "sport", "红色跑道外接矩形 396×130 px；环形跑道本体外沿 x[373,753]（73.85 m 宽），顶/底直道含 100m 直道外沿"),
    ("pond",    "两方池塘（蓝底池塘区）", (349.0, 468.0, 242.0, 286.0), "landscape", "浅蓝圆角块 119×44 px，内含两处塘形（左「池」右「塘」）"),
    ("taoli",   "桃李园（主绿篱）", (474.0, 616.0, 250.0, 280.0), "landscape", "左块 x[474,545]、右块 x[554,615]；北侧另有两条小绿篱 x[496,542]/[580,625], y[229,236]"),
    ("guihua",  "桂花园（6 段绿篱）", (342.0, 731.0, 340.0, 354.0), "landscape", "6 段各 56×14 px（x 起 342/410/477/546/611/676），复字「桂 花 园 桂 花 园」"),
    ("futsal",  "五人制足球场", (67.0, 153.0, 476.0, 505.0), "sport", "绿色球场 86×29 px"),
    ("bball_w1", "西侧篮球场 1", (222.0, 253.0, 414.0, 449.0), "sport", "31×35 px"),
    ("bball_w2", "西侧篮球场 2", (273.0, 304.0, 414.0, 449.0), "sport", "31×35 px"),
    ("bball_s1", "南沿篮球场 1（「篮」）", (434.0, 465.0, 537.0, 564.0), "sport", "31×27 px"),
    ("bball_s2", "南沿篮球场 2（「球」）", (476.0, 506.0, 537.0, 564.0), "sport", "30×27 px"),
    ("bball_s3", "南沿篮球场 3（「场」）", (516.0, 546.0, 537.0, 564.0), "sport", "30×27 px"),
    ("pickle",  "匹克球场", (561.0, 629.0, 535.0, 566.0), "sport", "蓝色场地 68×31 px（图上新增、计划未列）"),
    ("volley",  "排球场", (634.0, 683.0, 540.0, 566.0), "sport", "红框绿场 49×26 px"),
    ("bike",    "非机动车棚", (831.0, 900.0, 400.0, 531.0), "site", "灰色停车场 69×131 px，四周及内部有树冠点；边界 ±0.6 m"),
    ("water_ne", "东北水体（含栈桥）", (700.0, 853.0, 195.0, 304.0), "landscape", "浅蓝水面 153×109 px；白色「栈桥」自 (774,196) 折向 (772,240)→(739,262)→(739,303)"),
    ("corridor", "阅读长廊", (705.0, 841.0, 186.0, 197.0), "site", "光明院南、东北水体北的细线框长廊，136×11 px（只记录，不新增 interior）"),
    ("plaza",   "校友广场（圆形花坛外圈）", (740.0, 795.0, 339.0, 378.0), "site", "椭圆环 56×39 px，中心花坛 + 白色环路 + 绿篱；标注「校友广场」在 y328..337"),
    ("kongzi_base", "孔子雕像底座", (783.0, 815.0, 309.0, 327.0), "site", "灰色底座方块 32×18 px，上立铜像图标"),
]

# 3.3 点位（像素）
POINTS = [
    ("孔子雕像", (797.0, 316.0), "铜像图标中心；底座见 rect kongzi_base"),
    ("东门门楼图标", (832.0, 530.5), "红色门楼图标 x[825,839], y[523,538]，位于开口东侧"),
    ("西门门楼图标", (167.5, 531.0), "红色门楼图标 x[159,176], y[524,538]，位于西南斜墙边"),
    ("锦绣亭", (694.0, 313.0), "圆亭图标中心（文字「锦绣亭」x[672,710], y[303,313]）；图上新增，计划未列"),
]

# 3.4 道路 / 通道（矩形带状，图上均未画路缘线，按两侧地物边界量取；给出中心线、宽、起止）
#     kind: 'ew' 东西向（中心 z 恒定，x 起止） / 'ns' 南北向（中心 x 恒定，z 起止）
ROADS = [
    {
        "key": "lantian", "name": "蓝田路", "kind": "ew",
        "px": (349.0, 795.0, 324.0, 340.0),   # x0,x1,y0,y1 (band)
        "note": "北缘=图书馆南门廊底/厚德楼门前(树列以南) py=324，南缘=桂花园绿篱北缘 py=340；路名绿字 x[515,599], y[322,335]；西端=图书馆西墙 x349，东端=龙门路西缘 x795；厚德楼南墙(y307)至路缘(324)间 17px≈3.30m 为门前树列前场（不计入车行道）；东端北角与孔子雕像底座在 x[783,795]×y[324,327] 有 12×3px≈2.3×0.6m 角部贴叠",
    },
    {
        "key": "jichun", "name": "继春路", "kind": "ew",
        "px": (300.0, 474.0, 220.0, 241.0),
        "note": "北缘=思德楼南墙(py220)，南缘=池塘蓝块北缘(py241)；路名绿字 x[364,428], y[226,232]；西起尚德楼北侧、东至桃李园西缘（图上未绘路缘，示意）",
    },
    {
        "key": "longmen", "name": "龙门路", "kind": "ns",
        "px": (795.0, 811.0, 377.0, 545.0),
        "note": "西缘=校友广场/桂花园东侧树列(x795)，东缘=车棚西侧树列(x811)；路名绿字竖排 x[790,814], y[420,494]；北起校友广场南缘(py377)，南至南界东门门线(py545)；穿过广场段(y338..377)并入校友广场",
    },
    {
        "key": "fengtong", "name": "风通路（图上竖排绿字，首字被红箭头遮挡，记作风通路待核）", "kind": "ns",
        "px": (620.0, 648.0, 232.0, 326.0),
        "note": "西缘=知行楼/桃李园东缘(x≈616..625)，东缘=灰色块西缘(x=653)；绿字 x[628,633], y[256,289]；北接继春路/蓝田路，南抵校友广场北；示意",
    },
    {
        "key": "teach_walk", "name": "三栋教学楼南侧步道", "kind": "ew",
        "px": (343.0, 735.0, 379.0, 393.0),
        "note": "北缘=三栋教学楼南墙(py≈379)，南缘=田径场北外沿(py=393)；x 起腾文楼西墙343，止汇文楼东墙735；净宽 14 px = 2.72 m（<3 m 验收线，见未决项）",
    },
]

# 3.5 折线（像素）—— 边界 / 环线 / 栈桥
POLYLINES = [
    ("south_wall", "南墙/南界折线", "boundary",
     [(0, 510), (170, 541), (302, 565), (690, 562), (760, 548), (932, 547)],
     "自西端(0,510)沿西南斜墙至西门(170,541)，再斜至(302,565)；中段被图幅下缘裁切(y≈565)；东段收至东南角(932,547)"),
    ("west_wall", "西界折线（阶梯）", "boundary",
     [(35, 174), (35, 248), (152, 248), (152, 312), (319, 312), (319, 372), (4, 372), (4, 510)],
     "自山脚(35,174)南下，遇外凸地块三级台阶(35→152→319→4)至西南角(4,510)"),
    ("east_wall", "东界", "boundary",
     [(932, 288), (932, 547)],
     "x=932 竖直线；y<288 段图面为空白浅底至图右缘(993)，未绘边界"),
    ("hill_foot", "北侧飞凤山脚线", "boundary",
     [(35, 174), (175, 169), (385, 155), (455, 139), (525, 123), (595, 109), (665, 98), (735, 92), (805, 86), (875, 76), (945, 72)],
     "深绿山体下缘，逐 35px 取样（可容纳 28px 缺口过滤山道白线）；山脚线以北为飞凤山"),
    ("ring_road", "宿舍前场—服务大楼—图书馆环线（示意）", "road",
     [(762, 188), (836, 191), (878, 208), (886, 230), (853.5, 236), (853.5, 300), (842, 328), (800, 334), (794, 332), (735, 332), (349, 332)],
     "图上无路缘线：沿开放场地取节点——光明院前场(762,188)→阅读长廊东端(836,191)→服务大楼北侧空场(878,208..886,230)→服务大楼西侧缝隙(853.5,236..300，图宽仅约4px≈0.8m)→孔子雕像东南(842,328→800,334)→蓝田路东端(794,332)→沿蓝田路中心线西行至图书馆(349,332)"),
    ("bridge", "栈桥（东北水体内白色步道）", "site",
     [(774, 196), (772, 240), (739, 262), (739, 303)],
     "白色步道中心线，位于东北水体内"),
]

# 3.6 校门开口（沿边界）
GATES = [
    ("east", "东门", (795.0, 822.0), 545.0,
     "开口=龙门路西缘 x795 至门楼图标西缘 x822 之间 27 px = 5.24 m；门线在南界 py=545；门楼图标心 (832,530.5) 在东侧"),
    ("west", "西门", (159.0, 176.0), 539.0,
     "开口=门楼图标及斜墙开口 x159..176 共 17 px = 3.30 m；门线在西南斜墙 py≈539（该处墙线 y=511+0.177x≈539）；图标心 (167.5,531)"),
]

# ---------------------------------------------------------------------------
# 4. 计划 §2.3 草案（仅用于差异清单）
# ---------------------------------------------------------------------------
DRAFT = {
    "东门": {"c": (40.0, 32.0), "size": (5.0, None), "note": "开口 x[37.5,42.5], 门线 z=32"},
    "西门": {"c": (-46.0, 32.0), "size": (6.0, None), "note": "开口 x[-49,-43]"},
    "龙门路": {"c": (40.0, 17.0), "size": (6.0, 30.0), "note": "x=40, z 32→2, 宽6"},
    "蓝田路": {"c": (6.0, -12.0), "size": (56.0, 5.0), "note": "z=-12, x -22→34, 宽5"},
    "校友广场": {"c": (35.0, 1.0), "size": (14.0, 12.0), "note": "约14×12"},
    "孔子雕像": {"c": (31.0, -3.0), "size": None, "note": ""},
    "汇文楼": {"c": (10.0, -3.0), "size": (24.0, 12.0), "note": "24×12×16.2"},
    "鸿文楼": {"c": (-12.5, -3.0), "size": (13.0, 11.0), "note": "13×11"},
    "腾文楼": {"c": (-30.0, -3.0), "size": (16.0, 11.0), "note": "16×11"},
    "图书馆": {"c": (-16.0, -21.0), "size": (11.0, 14.0), "note": "11×14"},
    "厚德楼": {"c": (6.0, -21.0), "size": (24.0, 12.0), "note": "约24×12"},
    "尚德楼": {"c": (-36.0, -28.0), "size": None, "note": ""},
    "思德楼": {"c": (-16.0, -42.0), "size": None, "note": "P4-2 示意24×12×16"},
    "知行楼": {"c": (2.0, -42.0), "size": None, "note": "P4-2 示意20×12×12"},
    "敏行楼": {"c": (-46.0, -4.0), "size": (20.0, 12.0), "note": "P4-3 示意20×12×15"},
    "智华楼": {"c": (-46.0, 8.0), "size": (24.0, 14.0), "note": "P4-3 示意24×14×18"},
    "体育馆": {"c": (-30.0, 8.0), "size": (24.0, 14.0), "note": "P4-3 示意24×14×10"},
    "报告厅": {"c": (-30.0, 19.0), "size": (20.0, 10.0), "note": "P4-3 示意20×10×8"},
    "服务大楼": {"c": (47.0, -28.0), "size": (22.0, 14.0), "note": "约22×14, x[36,58], z[-35,-21]"},
    "光明院": {"c": (32.0, -44.0), "size": (20.0, 12.0), "note": "20×12×12"},
    "前进院": {"c": (32.0, -56.0), "size": None, "note": "P4-4 示意20×10×10"},
    "红专院 1": {"c": (-44.0, -36.0), "size": None, "note": ""},
    "红专院 2": {"c": (-44.0, -48.0), "size": None, "note": ""},
    "向阳院 1": {"c": (-18.0, -50.0), "size": None, "note": ""},
    "向阳院 2": {"c": (4.0, -50.0), "size": None, "note": ""},
    "人才楼（北）": {"c": (-54.0, -45.0), "size": None, "note": "草案人才楼×2 (-54,-45)/(-54,-39)（未编号）"},
    "人才楼（南）": {"c": (-54.0, -39.0), "size": None, "note": ""},
    "两方池塘（蓝底池塘区）": {"c": (-12.0, -31.0), "size": (12.0, 6.0), "note": "约12×6"},
    "桃李园（主绿篱）": {"c": (6.0, -31.0), "size": (16.0, 8.0), "note": "约16×8"},
    "田径场（含直道外沿）": {"c": (0.0, 20.0), "size": (54.0, 28.0), "note": "草案约54×28, x[-27,27], z[6,34]"},
    "非机动车棚": {"c": (31.0, 19.0), "size": (14.0, 18.0), "note": "x[24,38], z[10,28]"},
    "西南体育组团": {"c": (-45.0, 21.0), "size": (22.0, 18.0), "note": "草案五人制/篮球场 x[-56,-34], z[12,30]"},
}

# ---------------------------------------------------------------------------
# 5. 计算
# ---------------------------------------------------------------------------
def build_all():
    out = {"buildings": [], "rects": [], "points": [], "roads": [], "polylines": [], "gates": []}
    for name, r, h, note in BUILDINGS:
        d = rect_world(r)
        d.update(name=name, height=h, note=note, cat="building")
        out["buildings"].append(d)
    for key, name, r, cat, note in RECTS:
        d = rect_world(r)
        d.update(key=key, name=name, cat=cat, note=note)
        out["rects"].append(d)
    for name, (px, py), note in POINTS:
        out["points"].append({"name": name, "px": (px, py), "w": to_world(px, py), "note": note})
    for rd in ROADS:
        x0, x1, y0, y1 = rd["px"]
        d = {
            "key": rd["key"], "name": rd["name"], "kind": rd["kind"], "note": rd["note"],
            "px": rd["px"],
            "x": (round(X(x0), 2), round(X(x1), 2)),
            "z": (round(Z(y0), 2), round(Z(y1), 2)),
        }
        if rd["kind"] == "ew":
            d["centerline"] = {"z": round(Z((y0 + y1) / 2.0), 2), "x_from": round(X(x0), 2), "x_to": round(X(x1), 2)}
            d["width"] = round((y1 - y0) * S, 2)
        else:
            d["centerline"] = {"x": round(X((x0 + x1) / 2.0), 2), "z_from": round(Z(y0), 2), "z_to": round(Z(y1), 2)}
            d["width"] = round((x1 - x0) * S, 2)
        out["roads"].append(d)
    for key, name, cat, pts, note in POLYLINES:
        wp = [to_world(p[0], p[1]) for p in pts]
        out["polylines"].append({"key": key, "name": name, "cat": cat, "px": pts, "w": wp, "note": note})
    for key, name, (gx0, gx1), gy, note in GATES:
        out["gates"].append({
            "key": key, "name": name, "px_x": (gx0, gx1), "px_y": gy,
            "x": (round(X(gx0), 2), round(X(gx1), 2)), "z": round(Z(gy), 2),
            "center": (round(X((gx0 + gx1) / 2.0), 2), round(Z(gy), 2)),
            "width": round((gx1 - gx0) * S, 2), "note": note,
        })
    return out


def find_res(data, key):
    alias = {"校友广场": "plaza", "池塘": "pond", "桃李园": "taoli", "田径场": "track", "车棚": "bike"}
    k = alias.get(key, key)
    for b in data["buildings"]:
        if b["name"] == key or b["name"] == k:
            return b
    for r in data["rects"]:
        if r["key"] == k or r["name"] == key or r["name"] == k:
            return r
    for r in data["roads"]:
        if r["key"] == k or r["name"] == key or r["name"] == k:
            return r
    return None


def relation_checks(data):
    """§2.4 六条相对关系 —— 逐条数值验证。返回 [(idx, text, ok, detail)]"""
    B = {b["name"]: b for b in data["buildings"]}
    R = {r["key"]: r for r in data["rects"]}
    RD = {r["key"]: r for r in data["roads"]}
    G = {g["key"]: g for g in data["gates"]}
    P = {p["name"]: p for p in data["points"]}
    res = []

    # 1 东门(东南角) → 正北龙门路 → 校友广场；广场西接蓝田路直抵图书馆
    east, lm, plaza, lt = G["east"], RD["longmen"], R["plaza"], RD["lantian"]
    lib = B["图书馆"]
    in_gate = east["x"][0] - 0.01 <= lm["centerline"]["x"] <= east["x"][1]
    ok1a = in_gate  # 龙门路中心线落在东门开口内
    ok1b = east["z"] > plaza["c"][1] + 20  # 东门在广场以南 ≥20m
    ok1c = plaza["x"][1] <= lm["x"][0] + 1.0   # 广场东缘贴龙门路西缘
    ok1d = abs(lt["x"][1] - lm["x"][0]) <= 1.0 and (plaza["x"][0] >= lt["x"][0] - 1.0 and plaza["c"][1] > lt["centerline"]["z"])  # 蓝田路东端接龙门路/广场北侧
    ok1e = lt["x"][0] <= lib["x"][0] + 0.5 and abs(lt["z"][0] - lib["z"][1]) <= 0.1 and (lt["z"][0] <= lt["centerline"]["z"] <= lt["z"][1])  # 西端=图书馆西墙，路带北缘贴图书馆南门廊
    detail1 = (
        "东门开口 x∈[%.2f, %.2f]，中心 (%.2f, %.2f)；龙门路中心线 x=%.2f 落在开口内（距开口西缘 %.2f m / 东缘 %.2f m），南北向 z %.2f→%.2f；"
        "校友广场中心 (%.2f, %.2f)，东门在其正南 %.2f m；广场东缘 x=%.2f 贴龙门路西缘 x=%.2f（差 %.2f m）；"
        "蓝田路中心线 z=%.2f，带 z∈[%.2f, %.2f]，x %.2f…%.2f，东端=龙门路西缘（Δ=%.2f m），"
        "西端=图书馆西墙 x=%.2f（Δ=%.2f m）；图书馆 z∈[%.2f, %.2f]，路带北缘 z=%.2f 贴图书馆南门廊底(y324)，路心在图书馆南缘外 %.2f m"
        % (east["x"][0], east["x"][1], east["center"][0], east["center"][1], lm["centerline"]["x"],
           lm["centerline"]["x"] - east["x"][0], east["x"][1] - lm["centerline"]["x"],
           lm["centerline"]["z_from"], lm["centerline"]["z_to"],
           plaza["c"][0], plaza["c"][1], east["z"] - plaza["c"][1], plaza["x"][1], lm["x"][0], abs(plaza["x"][1] - lm["x"][0]),
           lt["centerline"]["z"], lt["z"][0], lt["z"][1], lt["x"][0], lt["x"][1], abs(lt["x"][1] - lm["x"][0]),
           lib["x"][0], abs(lt["x"][0] - lib["x"][0]), lib["z"][0], lib["z"][1], lt["z"][0], lt["centerline"]["z"] - lib["z"][1]))
    res.append((1, "东门(东南角)→正北龙门路→校友广场；广场西接蓝田路直抵图书馆", all([ok1a, ok1b, ok1c, ok1d, ok1e]), detail1))

    # 2 三栋教学楼自西向东：腾→鸿→汇；南侧步道紧邻田径场
    tw, hw, hui = B["腾文楼"], B["鸿文楼"], B["汇文楼"]
    walk, track = RD["teach_walk"], R["track"]
    ok2a = tw["c"][0] < hw["c"][0] < hui["c"][0]
    ok2b = abs(tw["c"][1] - hui["c"][1]) <= 0.5 and abs(hw["c"][1] - hui["c"][1]) <= 0.5
    ok2c = all(abs(b["z"][1] - walk["z"][0]) <= 0.5 for b in (tw, hw, hui)) and abs(walk["z"][1] - track["z"][0]) <= 0.5
    ok2d = walk["x"][0] <= tw["x"][0] + 0.5 and walk["x"][1] >= hui["x"][1] - 0.5
    detail2 = (
        "中心 x：腾文楼 %.2f < 鸿文楼 %.2f < 汇文楼 %.2f（间距 %.2f / %.2f m）；三者中心 z=%.2f/%.2f/%.2f；"
        "南墙 z=%.2f → 步道 z∈[%.2f, %.2f]（宽 %.2f m）→ 田径场北缘 z=%.2f，步道 x %.2f…%.2f 覆盖三栋 x %.2f…%.2f"
        % (tw["c"][0], hw["c"][0], hui["c"][0], hw["c"][0] - tw["c"][0], hui["c"][0] - hw["c"][0],
           tw["c"][1], hw["c"][1], hui["c"][1],
           hui["z"][1], walk["z"][0], walk["z"][1], walk["width"], track["z"][0],
           walk["x"][0], walk["x"][1], tw["x"][0], hui["x"][1]))
    res.append((2, "三栋教学楼自西向东：腾→鸿→汇；南侧步道紧邻田径场（图量 2.72m）", all([ok2a, ok2b, ok2c, ok2d]), detail2))

    # 3 图书馆在蓝田路北、厚德楼西；厚德楼北为桃李园；图书馆北为池塘
    hd, tl, pd = B["厚德楼"], R["taoli"], R["pond"]
    ok3a = lib["c"][0] < hd["c"][0]
    ok3b = tl["c"][1] < hd["c"][1] and tl["z"][1] <= hd["z"][0] + 0.5 and abs(tl["c"][0] - hd["c"][0]) <= 2.0
    ok3c = pd["c"][1] < lib["c"][1] and pd["z"][1] <= lib["z"][0] + 0.5 and abs(pd["x"][0] - lib["x"][0]) <= 1.0
    detail3 = (
        "图书馆中心 (%.2f, %.2f) 在厚德楼 (%.2f, %.2f) 西侧 %.2f m；蓝田路心 z=%.2f 在两者南侧（高于两者底面 %.2f / %.2f m）；"
        "桃李园 z∈[%.2f, %.2f] 在厚德楼 z∈[%.2f, %.2f] 以北（北缘距厚德楼北墙 %.2f m），中心 x 对齐偏差 %.2f m；"
        "池塘 z∈[%.2f, %.2f] 在图书馆 z∈[%.2f, %.2f] 以北（北缘距图书馆北墙 %.2f m），西缘 x 对齐偏差 %.2f m"
        % (lib["c"][0], lib["c"][1], hd["c"][0], hd["c"][1], hd["c"][0] - lib["c"][0], lt["centerline"]["z"],
           lt["centerline"]["z"] - lib["z"][1], lt["centerline"]["z"] - hd["z"][1],
           tl["z"][0], tl["z"][1], hd["z"][0], hd["z"][1], hd["z"][0] - tl["z"][1], abs(tl["c"][0] - hd["c"][0]),
           pd["z"][0], pd["z"][1], lib["z"][0], lib["z"][1], lib["z"][0] - pd["z"][1], abs(pd["x"][0] - lib["x"][0])))
    res.append((3, "图书馆在蓝田路北、厚德楼西；厚德楼北为桃李园；图书馆北为池塘", all([ok3a, ok3b, ok3c]), detail3))

    # 4 女生宿舍（光明院）在东北山脚，男生公寓（红专院）在西北，两者分居不并排
    gm, hz1, hz2 = B["光明院"], B["红专院 1"], B["红专院 2"]
    ok4 = gm["c"][0] > 0 and hz1["x"][1] < 0 and hz2["x"][1] < 0 and (gm["c"][0] - max(hz1["c"][0], hz2["c"][0])) > 50
    detail4 = (
        "光明院中心 (%.2f, %.2f)，x 范围 %.2f…%.2f（东北）；红专院 1/2 中心 (%.2f, %.2f)/(%.2f, %.2f)，x 范围 %.2f…%.2f（西北）；"
        "东西向分离 %.2f m，分居校园两侧不并排；光明院北墙距山脚线≈%.1f m（山脚线在 x=762 处 z≈-51.1），红专院 2 北墙距山脚线≈%.1f m（山脚线在 x=231 处 z≈-36.4）"
        % (gm["c"][0], gm["c"][1], gm["x"][0], gm["x"][1], hz1["c"][0], hz1["c"][1], hz2["c"][0], hz2["c"][1],
           hz2["x"][0], hz2["x"][1], gm["c"][0] - max(hz1["c"][0], hz2["c"][0]),
           abs(Z(171) - Z(91.0)), abs(Z(181) - Z(167.5))))
    res.append((4, "光明院在东北山脚、红专院在西北，两者分居不并排", ok4, detail4))

    # 5 服务大楼在校园东缘、光明院东南；东门→龙门路在其西南侧通到校友广场
    sv = B["服务大楼"]
    ok5a = sv["x"][1] >= X(932) - 0.5   # 东墙=校园东界
    ok5b = sv["c"][0] > gm["c"][0] and sv["c"][1] > gm["c"][1]
    ok5c = east["center"][0] < sv["c"][0] and east["center"][1] > sv["c"][1] and plaza["c"][1] > sv["c"][1]
    detail5 = (
        "服务大楼中心 (%.2f, %.2f)，东墙 x=%.2f = 校园东界 x=%.2f；光明院中心 (%.2f, %.2f)，服务大楼在其东偏 %.2f m、南偏 %.2f m；"
        "东门中心 (%.2f, %.2f) 在服务大楼西偏 %.2f m、南偏 %.2f m；龙门路 x=%.2f 自 z=%.2f 通至校友广场南缘 z=%.2f（广场中心 z=%.2f）"
        % (sv["c"][0], sv["c"][1], sv["x"][1], X(932.0), gm["c"][0], gm["c"][1], sv["c"][0] - gm["c"][0], sv["c"][1] - gm["c"][1],
           east["center"][0], east["center"][1], sv["c"][0] - east["center"][0], east["center"][1] - sv["c"][1],
           lm["centerline"]["x"], lm["centerline"]["z_from"], lm["centerline"]["z_to"], plaza["c"][1]))
    res.append((5, "服务大楼在校园东缘、光明院东南；东门→龙门路在其西南侧通到校友广场", all([ok5a, ok5b, ok5c]), detail5))

    # 6 西南角为体育/实验组团；西门在西南角南墙；北侧整面为飞凤山（不可达）
    minx, zh, ty, bt = B["敏行楼"], B["智华楼"], B["体育馆"], B["报告厅"]
    fs, bw1, bw2 = R["futsal"], R["bball_w1"], R["bball_w2"]
    west = G["west"]
    ok6a = all(b["c"][0] < -45 for b in (minx, zh, ty, bt)) and all(r["c"][0] < -45 for r in (fs, bw1, bw2))
    ok6b = west["center"][0] < -60 and west["center"][1] > 30
    # 山脚线整条位于所有建筑/场地以北：按各要素 x 范围插值山脚线 z，要求 要素最北缘 z >= 山脚线 z（更南）
    hill_px = [p for p in data["polylines"] if p["key"] == "hill_foot"][0]["px"]

    def hill_z_at_px(px):
        for i in range(len(hill_px) - 1):
            x0, y0 = hill_px[i]
            x1, y1 = hill_px[i + 1]
            if x0 <= px <= x1:
                return y0 + (y1 - y0) * (px - x0) / (x1 - x0)
        return hill_px[-1][1] if px > hill_px[-1][0] else hill_px[0][1]

    gaps = []
    for b in list(data["buildings"]) + [r for r in data["rects"] if r["key"] not in ("water_ne", "corridor")]:
        px0, px1, py0, py1 = b["px"]
        # 在最北（y 最小）边上取三点，与该处山脚线比较；世界 z 差 = (py0 - hill_y)*S
        hz = min(hill_z_at_px(px0), hill_z_at_px((px0 + px1) / 2), hill_z_at_px(px1))
        gaps.append(((py0 - hz) * S, b["name"]))
    gaps.sort()
    ok6c = gaps[0][0] >= -0.01
    hill = [p for p in data["polylines"] if p["key"] == "hill_foot"][0]["w"]
    detail6 = (
        "敏行楼 (%.2f, %.2f)、智华楼 (%.2f, %.2f)、体育馆 (%.2f, %.2f)、报告厅 (%.2f, %.2f)、五人制 (%.2f, %.2f)、西篮球场 (%.2f, %.2f)/(%.2f, %.2f) 全部位于 x<-45 的西南角；"
        "西门中心 (%.2f, %.2f)（x<-60、z>30，西南斜墙）；飞凤山脚线世界坐标 z 自西端 %.2f 渐降至东端 %.2f（全线在北）；"
        "各建筑/场地北缘距山脚线最小净距 %.2f m（%s），全部位于山脚线以南（无越线）"
        % (minx["c"][0], minx["c"][1], zh["c"][0], zh["c"][1], ty["c"][0], ty["c"][1], bt["c"][0], bt["c"][1],
           fs["c"][0], fs["c"][1], bw1["c"][0], bw1["c"][1], bw2["c"][0], bw2["c"][1],
           west["center"][0], west["center"][1], hill[0][1], hill[-1][1], gaps[0][0], gaps[0][1]))
    res.append((6, "西南角为体育/实验组团；西门在西南角南墙；北侧整面为飞凤山（不可达）", all([ok6a, ok6b, ok6c]), detail6))
    return res


def diffs_vs_draft(data):
    rows = []
    for name, dr in DRAFT.items():
        if name == "西南体育组团":
            xs = [r for r in data["rects"] if r["key"] in ("futsal", "bball_w1", "bball_w2")]
            x0, x1 = min(r["x"][0] for r in xs), max(r["x"][1] for r in xs)
            z0, z1 = min(r["z"][0] for r in xs), max(r["z"][1] for r in xs)
            cx, cz, w, d = (x0 + x1) / 2, (z0 + z1) / 2, x1 - x0, z1 - z0
            rows.append((name, dr, (round(cx, 2), round(cz, 2)), (round(w, 2), round(d, 2)),
                         round(cx - dr["c"][0], 2), round(cz - dr["c"][1], 2), "复合项：三人制+两篮球场外包"))
            continue
        if name in ("东门", "西门"):
            g = [x for x in data["gates"] if x["name"] == name][0]
            c, size = g["center"], (g["width"], None)
            dc = (round(c[0] - dr["c"][0], 2), round(c[1] - dr["c"][1], 2))
            rows.append((name, dr, c, size, dc[0], dc[1], ""))
            continue
        if name in ("龙门路", "蓝田路"):
            r = [x for x in data["roads"] if x["name"] == name][0]
            if name == "龙门路":
                c = (r["centerline"]["x"], round((r["centerline"]["z_from"] + r["centerline"]["z_to"]) / 2, 2))
                size = (r["width"], round(abs(r["centerline"]["z_from"] - r["centerline"]["z_to"]), 2))
            else:
                c = (round((r["centerline"]["x_from"] + r["centerline"]["x_to"]) / 2, 2), r["centerline"]["z"])
                size = (round(abs(r["centerline"]["x_to"] - r["centerline"]["x_from"]), 2), r["width"])
            rows.append((name, dr, c, size, round(c[0] - dr["c"][0], 2), round(c[1] - dr["c"][1], 2), ""))
            continue
        if name == "孔子雕像":
            p = [x for x in data["points"] if x["name"] == "孔子雕像"][0]
            rows.append((name, dr, p["w"], None, round(p["w"][0] - dr["c"][0], 2), round(p["w"][1] - dr["c"][1], 2), ""))
            continue
        e = find_res(data, name)
        rows.append((name, dr, e["c"], e["size"], round(e["c"][0] - dr["c"][0], 2), round(e["c"][1] - dr["c"][1], 2), ""))
    return rows


# ---------------------------------------------------------------------------
# 6. 叠图（半透明描边回画原图）
# ---------------------------------------------------------------------------
def draw_overlay(data, src_path=SRC, out_path=OVERLAY):
    im = Image.open(src_path).convert("RGBA")
    K = 2
    W, H = im.size
    big = im.resize((W * K, H * K), Image.LANCZOS)
    ov = Image.new("RGBA", big.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(ov)
    try:
        font = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 15)
        fsmall = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 12)
    except Exception:
        font = fsmall = ImageFont.load_default()

    def P(px, py):
        return (px * K, py * K)

    def rect(x0, x1, y0, y1, outline, fill, width=2):
        d.rectangle([x0 * K, y0 * K, x1 * K - 1, y1 * K - 1], outline=outline, fill=fill, width=width)

    def label(x, y, text, color=(255, 255, 255, 255), f=None, anchor="la"):
        f = f or fsmall
        # 描边提升可读性
        for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
            d.text((x * K + dx, y * K + dy), text, font=f, fill=(0, 0, 0, 220), anchor=anchor)
        d.text((x * K, y * K), text, font=f, fill=color, anchor=anchor)

    C_BLD = (0, 230, 255, 255)
    F_BLD = (0, 200, 255, 46)
    C_SPT = (255, 120, 255, 255)
    F_SPT = (255, 90, 255, 40)
    C_LND = (120, 255, 120, 255)
    F_LND = (80, 255, 80, 40)
    C_SITE = (255, 210, 0, 255)
    F_SITE = (255, 210, 0, 36)
    C_ROAD = (255, 235, 60, 255)
    F_ROAD = (255, 235, 60, 40)
    C_BND = (255, 70, 70, 255)

    # 建筑
    for b in data["buildings"]:
        x0, x1, y0, y1 = b["px"]
        rect(x0, x1, y0, y1, C_BLD, F_BLD)
    # 场地/景观
    for r in data["rects"]:
        x0, x1, y0, y1 = r["px"]
        if r["cat"] == "sport":
            rect(x0, x1, y0, y1, C_SPT, F_SPT)
        elif r["cat"] == "landscape":
            rect(x0, x1, y0, y1, C_LND, F_LND)
        else:
            rect(x0, x1, y0, y1, C_SITE, F_SITE)
    # 道路带
    for r in data["roads"]:
        x0, x1, y0, y1 = r["px"]
        rect(x0, x1, y0, y1, C_ROAD, F_ROAD, 1)
        if r["kind"] == "ew":
            cy = (y0 + y1) / 2.0
            d.line([P(x0, cy), P(x1, cy)], fill=(255, 120, 0, 255), width=2)
        else:
            cx = (x0 + x1) / 2.0
            d.line([P(cx, y0), P(cx, y1)], fill=(255, 120, 0, 255), width=2)
    # 折线
    for pl in data["polylines"]:
        pts = [P(p[0], p[1]) for p in pl["px"]]
        if pl["key"] == "hill_foot":
            d.line(pts, fill=C_BND, width=4)
        elif pl["key"] in ("south_wall", "west_wall", "east_wall"):
            d.line(pts, fill=C_BND, width=4)
        elif pl["key"] == "ring_road":
            d.line(pts, fill=(255, 160, 30, 255), width=3)
        else:
            d.line(pts, fill=(255, 255, 255, 230), width=2)
    # 点位
    for p in data["points"]:
        x, y = p["px"]
        d.ellipse([(x - 3) * K, (y - 3) * K, (x + 3) * K, (y + 3) * K], outline=C_SITE, width=2)
    # 标签（短名）
    SHORT = {
        "汇文楼": "汇文楼 24.00m", "鸿文楼": "鸿文楼", "腾文楼": "腾文楼", "图书馆": "图书馆", "厚德楼": "厚德楼",
        "尚德楼": "尚德楼", "思德楼": "思德楼", "知行楼": "知行楼", "敏行楼": "敏行楼", "智华楼": "智华楼",
        "体育馆": "体育馆", "报告厅": "报告厅", "服务大楼": "服务大楼", "光明院": "光明院", "前进院": "前进院",
        "向阳院 1": "向阳院1", "向阳院 2": "向阳院2", "红专院 2": "红专院2", "红专院 1": "红专院1",
        "人才楼（北）": "人才楼N", "人才楼（南）": "人才楼S",
    }
    for b in data["buildings"]:
        x0, x1, y0, y1 = b["px"]
        label(x0 + 1, y0 - 1, SHORT.get(b["name"], b["name"]), (255, 255, 255, 255), fsmall, "ld")
    SHORT_R = {"track": "田径场", "pond": "池塘", "taoli": "桃李园", "guihua": "桂花园", "futsal": "五人制",
               "pickle": "匹克球场", "volley": "排球场", "bike": "非机动车棚", "water_ne": "东北水体", "corridor": "阅读长廊",
               "plaza": "校友广场", "kongzi_base": "孔子像底座"}
    for r in data["rects"]:
        x0, x1, y0, y1 = r["px"]
        if r["key"] in SHORT_R:
            label(x0 + 1, y1 + 1, SHORT_R[r["key"]], (255, 255, 255, 255), fsmall, "la")
    label(352, 334, "蓝田路", (255, 255, 255, 255), fsmall, "la")
    label(300, 208.5, "继春路", (255, 255, 255, 255), fsmall, "la")
    label(811, 377, "龙门路", (255, 255, 255, 255), fsmall, "ra")
    label(811, 560, "东门", (255, 255, 255, 255), fsmall, "ra")
    label(130, 555, "西门", (255, 255, 255, 255), fsmall, "la")
    label(649, 260, "风通路?", (255, 255, 255, 255), fsmall, "la")
    label(343, 393, "南侧步道 2.72m", (255, 255, 255, 255), fsmall, "ld")
    label(742, 186, "环线(示意)", (255, 190, 80, 255), fsmall, "la")

    # 图例（左上角空白山体处）
    d.rectangle([8 * K, 62 * K, 330 * K, 148 * K], fill=(0, 0, 0, 120))
    label(12, 64, "P1-1 量取叠图  s=%.3f m/px  原点=田径场中心(561.0,458.0)->(0,20)" % S, (255, 255, 255, 255), fsmall)
    label(12, 80, "青=建筑  紫=运动场  绿=景观/水体  黄=场地/道路带/点位", (255, 255, 255, 255), fsmall)
    label(12, 96, "红=边界/山脚  橙线=路中心线/环线  橙点=点位", (255, 255, 255, 255), fsmall)
    label(12, 112, "汇文楼标尺: 123.64 px = 24.00 m  (腾 123.60 / 鸿 125.82)", (255, 255, 255, 255), fsmall)

    out = Image.alpha_composite(big, ov).convert("RGB")
    out.save(out_path, "PNG")
    return out_path


# ---------------------------------------------------------------------------
# 7. 主流程
# ---------------------------------------------------------------------------
def main():
    os.chdir(ROOT)
    l, r = verify_scale_from_image()
    print("SCALE  verify: 汇文楼 L=%.2f R=%.2f W=%.2f px (常量 %.2f..%.2f, W=%.2f)" % (l, r, r - l, HUIWEN_L_MEAS, HUIWEN_R_MEAS, HUIWEN_PX))
    if abs(l - HUIWEN_L_MEAS) > 0.8 or abs(r - HUIWEN_R_MEAS) > 0.8:
        print("  WARN: 阈值法复测与常量差 >0.8 px，请复核！")
    print("SCALE  S = %.6f m/px  (1 m = %.3f px); 1 px=%.3f m; 原点像素 (%.1f, %.1f) -> 世界 (%.1f, %.1f)" % (S, 1 / S, S, OX, OY, ORIGIN_W[0], ORIGIN_W[1]))
    print("SCALE  checks: 腾文楼 %.2f px -> %.2f m; 鸿文楼 %.2f px -> %.2f m" % (
        TENG_R_MEAS - TENG_L_MEAS, (TENG_R_MEAS - TENG_L_MEAS) * S,
        HONG_R_MEAS - HONG_L_MEAS, (HONG_R_MEAS - HONG_L_MEAS) * S))
    print()

    data = build_all()

    print("=== BUILDINGS ===")
    for b in data["buildings"]:
        print("%-8s px[%7.2f,%7.2f]x[%6.1f,%6.1f] pxW=%6.2f pxH=%5.1f | c=(%7.2f,%7.2f) w×d=%5.2f×%5.2f | x[%.2f,%.2f] z[%.2f,%.2f] | %s" % (
            b["name"], b["px"][0], b["px"][1], b["px"][2], b["px"][3], b["px_w"], b["px_h"],
            b["c"][0], b["c"][1], b["size"][0], b["size"][1], b["x"][0], b["x"][1], b["z"][0], b["z"][1], b["height"]))
    print()
    print("=== RECTS ===")
    for b in data["rects"]:
        print("%-10s px[%7.1f,%7.1f]x[%6.1f,%6.1f] pxW=%6.1f pxH=%5.1f | c=(%7.2f,%7.2f) w×d=%5.2f×%5.2f | x[%.2f,%.2f] z[%.2f,%.2f]" % (
            b["key"], b["px"][0], b["px"][1], b["px"][2], b["px"][3], b["px_w"], b["px_h"],
            b["c"][0], b["c"][1], b["size"][0], b["size"][1], b["x"][0], b["x"][1], b["z"][0], b["z"][1]))
    print()
    print("=== POINTS ===")
    for p in data["points"]:
        print("%-8s px=(%.1f, %.1f) -> world %s" % (p["name"], p["px"][0], p["px"][1], p["w"]))
    print()
    print("=== ROADS ===")
    for r in data["roads"]:
        if r["kind"] == "ew":
            print("%-8s EW centerline z=%.2f, x %.2f -> %.2f (len %.2f m), width %.2f m | px band x[%.0f,%.0f] y[%.0f,%.0f]" % (
                r["key"], r["centerline"]["z"], r["centerline"]["x_from"], r["centerline"]["x_to"],
                r["centerline"]["x_to"] - r["centerline"]["x_from"], r["width"], *r["px"]))
        else:
            print("%-8s NS centerline x=%.2f, z %.2f -> %.2f (len %.2f m), width %.2f m | px band x[%.0f,%.0f] y[%.0f,%.0f]" % (
                r["key"], r["centerline"]["x"], r["centerline"]["z_from"], r["centerline"]["z_to"],
                r["centerline"]["z_to"] - r["centerline"]["z_from"], r["width"], *r["px"]))
    print()
    print("=== GATES ===")
    for g in data["gates"]:
        print("%-4s x[%.2f, %.2f] (w=%.2f m) z=%.2f center=%s | px x[%.0f,%.0f] y=%.0f" % (
            g["key"], g["x"][0], g["x"][1], g["width"], g["z"], g["center"], g["px_x"][0], g["px_x"][1], g["px_y"]))
    print()
    print("=== POLYLINES (world) ===")
    for pl in data["polylines"]:
        print("%-10s %s" % (pl["key"], pl["w"]))
    print()

    print("=== §2.4 RELATION CHECKS ===")
    for i, txt, ok, detail in relation_checks(data):
        print("[%s] R%d %s\n      %s" % ("PASS" if ok else "FAIL", i, txt, detail))
    print()

    print("=== DIFF vs DRAFT §2.3 (measured − draft) ===")
    n_diff = 0
    for name, dr, c, size, dx, dz, extra in diffs_vs_draft(data):
        dsize = ""
        dstat = 0
        if size and dr["size"]:
            dw = size[0] - dr["size"][0] if dr["size"][0] is not None else None
            dd = (size[1] - dr["size"][1]) if (dr["size"][1] is not None and size[1] is not None) else None
            dsize = " | size meas=%s draft=%s Δw=%s Δd=%s" % (size, dr["size"], None if dw is None else round(dw, 2), None if dd is None else round(dd, 2))
            if (dw is not None and abs(dw) > 1.5) or (dd is not None and abs(dd) > 1.5):
                dstat = 1
        if abs(dx) > 1.5 or abs(dz) > 1.5:
            dstat = 1
        n_diff += dstat
        print("%-12s draft c=%s size=%s -> meas c=%s%s | Δc=(%+.2f, %+.2f)%s %s" % (
            name, dr["c"], dr["size"], c, dsize, dx, dz, extra, "  <DIFF>" if dstat else "  (ok)"))
    print("DIFF count (|Δc|>1.5m or |Δsize|>1.5m): %d / %d" % (n_diff, len(DRAFT)))
    print()

    # 校园范围
    wx0, wx1 = X(4), X(932)
    wz_hill_min = Z(72)
    wz_south = Z(566)
    print("CAMPUS EXTENT: px x[4,932] y[72,566] -> world x[%.2f, %.2f] (%.2f m), z[%.2f, %.2f] (%.2f m)" % (
        wx0, wx1, wx1 - wx0, wz_hill_min, wz_south, wz_south - wz_hill_min))

    if "--no-png" not in sys.argv:
        p = draw_overlay(data)
        print("OVERLAY saved:", p)


if __name__ == "__main__":
    main()
