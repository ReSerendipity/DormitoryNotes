import numpy as np
from PIL import Image
def load(p): return np.asarray(Image.open(p).convert("RGB"),dtype=np.float32)
for tag,a,b in [("old seam (M7BJ code)","reports/p22-m7bj-dusk-1759.png","reports/p22-m7bj-dusk-1800.png"),
                ("new seam (M7BK code)","reports/p22-m7bk-dusk-1759.png","reports/p22-m7bk-dusk-1800.png")]:
    ia,ib=load(a),load(b); d=np.abs(ia-ib)
    print(f"{tag}: mean|d|={d.mean():.2f} rgb=({d[:,:,0].mean():.2f},{d[:,:,1].mean():.2f},{d[:,:,2].mean():.2f})")
