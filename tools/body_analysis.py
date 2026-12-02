import sys
sys.path.insert(0,"tools")
import numpy as np
d=np.load("reports/body_prims.npz"); pos=d["pos"]
for side,mask in [("R", pos[:,0]>0.02), ("L", pos[:,0]<-0.02)]:
    p=pos[mask]
    print(f"--- {side} leg-ish verts={len(p)}")
    for lo in np.arange(0.05,0.85,0.10):
        m=(p[:,1]>=lo)&(p[:,1]<lo+0.10)
        if m.sum()<5: continue
        q=p[m]
        cx=q[:,0].mean(); cz=q[:,2].mean()
        rr=np.sqrt((q[:,0]-cx)**2+(q[:,2]-cz)**2)
        print(f" y {lo:.2f}-{lo+0.10:.2f} n={m.sum():4d} cx={cx:.3f} cz={cz:.3f} r_med={np.median(rr):.3f} r_max={rr.max():.3f} x_max={q[:,0].max():.3f}")
