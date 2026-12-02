import json, struct, sys, os, glob

def glb_json(path):
    with open(path, 'rb') as f:
        data = f.read()
    magic, ver, length = struct.unpack_from('<III', data, 0)
    assert magic == 0x46546C67, path
    off = 12
    while off < length:
        clen, ctype = struct.unpack_from('<II', data, off)
        off += 8
        if ctype == 0x4E4F534A:  # JSON
            return json.loads(data[off:off+clen].decode('utf-8'))
        off += clen
    raise RuntimeError('no json')

root = sys.argv[1] if len(sys.argv) > 1 else r'assets/art/models/site'
files = sorted(glob.glob(os.path.join(root, '*.glb')))
tot_img = 0
rows = []
for p in files:
    j = glb_json(p)
    imgs = j.get('images', [])
    bvs = j.get('bufferViews', [])
    size = 0
    names = []
    for im in imgs:
        bi = im.get('bufferView')
        if bi is not None:
            size += bvs[bi].get('byteLength', 0)
        names.append(im.get('name') or im.get('mimeType', '?'))
    mats = len(j.get('materials', []))
    meshes = len(j.get('meshes', []))
    rows.append((os.path.basename(p), round(os.path.getsize(p) / 1048576, 1), len(imgs), round(size / 1048576, 1), mats, meshes, names))
    tot_img += size

print(f'{len(files)} glb, 内嵌图合计 {tot_img/1048576:.1f} MB')
print(f'{"file":34} {"MB":>6} {"img":>4} {"imgMB":>7} {"mat":>4} {"mesh":>4}')
for n, mb, ni, imb, nm, nme, names in sorted(rows, key=lambda r: -r[3]):
    print(f'{n:34} {mb:6.1f} {ni:4d} {imb:7.1f} {nm:4d} {nme:4d}')
    if len(sys.argv) > 2:
        print('      ', names)
# 唯一贴图名统计
from collections import Counter
c = Counter()
for *_, names in rows:
    for nm in names:
        c[nm] += 1
print('\n=== 贴图名出现次数 top15 ===')
for nm, k in c.most_common(15):
    print(f'{k:3d}  {nm}')
