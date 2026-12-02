import json
import struct
import sys

path = sys.argv[1]
with open(path, "rb") as f:
    data = f.read()
magic, version, length = struct.unpack_from("<III", data, 0)
off = 12
chunks = {}
while off < length:
    clen, ctype = struct.unpack_from("<II", data, off)
    chunks[ctype] = data[off + 8: off + 8 + clen]
    off += 8 + clen
doc = json.loads(chunks[0x4E4F534A].decode("utf-8"))
bin_chunk = chunks.get(0x004E4942, b"")
print("images:", len(doc.get("images", [])), "materials:", len(doc.get("materials", [])))
for i, img in enumerate(doc.get("images", [])):
    bv = doc["bufferViews"][img["bufferView"]]
    start = bv.get("byteOffset", 0)
    blob = bin_chunk[start:start + bv["byteLength"]]
    print(f"IMG {i} {img.get('mimeType')} bytes={len(blob)} name={img.get('name')}")
    if blob[:8] == b"\x89PNG\r\n\x1a\n":
        w, h = struct.unpack_from(">II", blob, 16)
        bit, color = blob[24], blob[25]
        print(f"  PNG {w}x{h} bit={bit} color={color}")
    out = path + f".img{i}.png"
    with open(out, "wb") as g:
        g.write(blob)
    print("  ->", out)
