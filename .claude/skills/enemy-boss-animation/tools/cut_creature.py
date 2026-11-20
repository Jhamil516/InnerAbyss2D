"""Salient cutout of a creature from a concept crop with rembg (IS-Net), then cleanup.
Usage: cut_creature.py <in.png> <out.png> [model] [erase_top_px] [erase_bottom_px]"""
import sys
import numpy as np
from PIL import Image
from rembg import remove, new_session
from scipy import ndimage

src, dst = sys.argv[1], sys.argv[2]
model = sys.argv[3] if len(sys.argv) > 3 else "isnet-general-use"
top = int(sys.argv[4]) if len(sys.argv) > 4 else 0
bottom = int(sys.argv[5]) if len(sys.argv) > 5 else 0
im = Image.open(src).convert("RGB")
out = remove(im, session=new_session(model), post_process_mask=True)
a = np.asarray(out).copy()
alpha = a[..., 3].astype(np.float32)
if top: alpha[:top] = 0
if bottom: alpha[-bottom:] = 0
solid = alpha > 40
lab, n = ndimage.label(solid)
if n:
    sizes = ndimage.sum(solid, lab, range(1, n + 1))
    big = sizes.max()
    keep = np.isin(lab, [i + 1 for i, s in enumerate(sizes) if s > big * .02])
    alpha = np.where(ndimage.binary_dilation(keep, iterations=2), alpha, 0)
# dark-matte removal: background maroon trapped between translucent blades/tendrils becomes
# transparent; creature tissue always has a bright channel (ivory, crimson or teal core)
rgb = a[..., :3].astype(np.float32)
maxc = rgb.max(axis=2)
alpha = alpha * np.clip((maxc - 44.0) / 30.0, 0.0, 1.0)
a[..., 3] = alpha.astype(np.uint8)
ys, xs = np.nonzero(a[..., 3] > 10)
a = a[max(0, ys.min() - 3):ys.max() + 4, max(0, xs.min() - 3):xs.max() + 4]
Image.fromarray(a, "RGBA").save(dst)
print(dst, a.shape)
