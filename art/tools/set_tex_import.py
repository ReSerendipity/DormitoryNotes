"""把资产贴图的导入压缩从 Lossless 改成 VRAM Compressed（BC7 / 法线 BC5）。

背景：S18 收口实测 vram 5535MB，其中 tex 5356MB——297 张 glb 内嵌图全是
compress/mode=0（RGBA8 + mipmap），单张 2048² 就占 21.3MB。改成 VRAM 压缩后
同样尺寸约 5.3MB，整包回落到 ~1.1GB。

用法：
  python art/tools/set_tex_import.py                # 干跑，只打印会改哪些
  python art/tools/set_tex_import.py --apply        # 落盘并删旧 .ctex（需再跑 godot --import）
  python art/tools/set_tex_import.py --apply --root assets/art/models --min 1024
"""
import argparse
import os
import re
import sys

NORMAL_HINT = re.compile(r'_normal(\.png)?$|_nrm(\.png)?$|_nor(\.png)?$', re.IGNORECASE)


def png_size(path):
    """读图片头拿宽高（PNG / JPEG），避免依赖 Pillow。"""
    with open(path, 'rb') as f:
        head = f.read(26)
        if len(head) >= 24 and head[:8] == b'\x89PNG\r\n\x1a\n':
            return int.from_bytes(head[16:20], 'big'), int.from_bytes(head[20:24], 'big')
        if head[:2] != b'\xff\xd8':
            return 0, 0
        f.seek(2)
        while True:
            marker = f.read(2)
            if len(marker) < 2 or marker[0] != 0xFF:
                return 0, 0
            code = marker[1]
            if code in (0xD8, 0xD9) or 0xD0 <= code <= 0xD7:
                continue
            raw = f.read(2)
            if len(raw) < 2:
                return 0, 0
            seg_len = int.from_bytes(raw, 'big')
            # SOF0..SOF15（除 DHT=C4 / JPG=C8 / DAC=CC）里带尺寸
            if 0xC0 <= code <= 0xCF and code not in (0xC4, 0xC8, 0xCC):
                body = f.read(5)
                if len(body) < 5:
                    return 0, 0
                h = int.from_bytes(body[1:3], 'big')
                w = int.from_bytes(body[3:5], 'big')
                return w, h
            f.seek(seg_len - 2, 1)


def find_pngs(root):
    for dirpath, _dirnames, filenames in os.walk(root):
        for name in filenames:
            if name.lower().endswith(('.png', '.jpg', '.jpeg')):
                yield os.path.join(dirpath, name)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--root', default='assets/art/models')
    ap.add_argument('--min', type=int, default=512, help='最大边 >= 该值才压')
    ap.add_argument('--apply', action='store_true')
    ap.add_argument('--normal-map', type=int, default=1, help='compress/normal_map 值')
    args = ap.parse_args()

    changed = 0
    skipped = 0
    freed_est = 0.0
    ctex_to_delete = []

    for png in sorted(find_pngs(args.root)):
        imp = png + '.import'
        if not os.path.isfile(imp):
            skipped += 1
            continue
        w, h = png_size(png)
        if max(w, h) < args.min:
            skipped += 1
            continue
        text = open(imp, 'r', encoding='utf-8').read()
        mode = re.search(r'^compress/mode=(\d+)', text, re.MULTILINE)
        if mode is None:
            skipped += 1
            continue
        # 先去扩展名：ai_hero_v3_normal.jpg 的词干是 *_normal，直接匹配文件名会漏掉。
        stem = os.path.splitext(os.path.basename(png))[0]
        is_normal = bool(NORMAL_HINT.search(stem))
        want_mode = '2'
        want_nm = str(args.normal_map if is_normal else 0)
        cur_nm = re.search(r'^compress/normal_map=(\d+)', text, re.MULTILINE)
        if mode.group(1) == want_mode and cur_nm is not None and cur_nm.group(1) == want_nm:
            skipped += 1
            continue

        # 显存估算：RGBA8+mip -> BC7+mip，约 1/4
        px = w * h
        freed_est += px * 4 * 1.33 / 1048576.0 - px * 1.0 * 1.33 / 1048576.0
        print(f'{png}  {w}x{h}  mode {mode.group(1)} -> 2  normal_map={want_nm}')
        changed += 1
        if not args.apply:
            continue
        new = re.sub(r'^compress/mode=\d+', f'compress/mode={want_mode}', text, count=1, flags=re.MULTILINE)
        if cur_nm is not None:
            new = re.sub(r'^compress/normal_map=\d+', f'compress/normal_map={want_nm}', new, count=1, flags=re.MULTILINE)
        else:
            new = new.replace('[params]\n', f'[params]\n\ncompress/normal_map={want_nm}\n', 1)
        with open(imp, 'w', encoding='utf-8', newline='\n') as f:
            f.write(new)
        for m in re.finditer(r'"res://([^"]+\.ctex)"', text):
            ctex_to_delete.append('.godot/imported/' + os.path.basename(m.group(1)))

    print(f'\n改 {changed} 张，跳过 {skipped} 张，预计省 {freed_est:.0f} MB 显存')
    if args.apply and ctex_to_delete:
        gone = 0
        for c in set(ctex_to_delete):
            if os.path.isfile(c):
                os.remove(c)
                gone += 1
        print(f'删掉旧 .ctex {gone} 个；接着跑 godot --headless --import 重建')
    elif not args.apply:
        print('（干跑；加 --apply 落盘）')
    return 0


if __name__ == '__main__':
    sys.exit(main())
