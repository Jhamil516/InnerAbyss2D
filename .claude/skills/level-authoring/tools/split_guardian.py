"""Acto III — Guardián del Umbral: clean the cut of the reference figure (dark haze and the floor glow of the sheet) and
split it into three aligned layers on the same canvas: the body (head, torso, core, legs, front tassels) and the two
groups of blade-wings, so the wings can swing from the shoulders while the body leans, crouches and lunges.
usage: <venv python> split_guardian.py <Resources/Enemies/act3 dir>"""
import os, sys
import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage

d = sys.argv[1]
im = np.asarray(Image.open(os.path.join(d, 'guardian_full.png')).convert('RGBA')).astype(np.float32)
h, w = im.shape[:2]
rgb, a = im[..., :3], im[..., 3]
lum = rgb @ np.array([.299, .587, .114])
mx, mn = rgb.max(-1), rgb.min(-1)
sat = (mx - mn) / np.maximum(mx, 1)
# 1) the dark haze between the blades: dark, low-saturation pixels go — outside the body column only
#    (the torso, neck and legs are dark by design)
yy, xx = np.mgrid[0:h, 0:w]
body_zone = (xx > w * .565) & (xx < w * .695)
haze = (lum < 70) & (sat < .55) & ~body_zone
a = np.where(haze, a * .1, a)
low_left = (xx < w * .32) & (yy > h * .50) & (lum < 95)
a = np.where(low_left, 0, a)
# 2) keep the figure: the largest solid component plus everything attached to it
solid = a > 90
lab, n = ndimage.label(solid)
sizes = ndimage.sum(solid, lab, range(1, n + 1))
keep = np.isin(lab, [i + 1 for i, s in enumerate(sizes) if s > sizes.max() * .03])
keep = ndimage.binary_dilation(keep, iterations=3)
a = np.where(keep, a, 0)
# 3) the sheet's floor glow (bottom-left orange strip, far from the feet) goes
floor_glow = (yy > h * .78) & ((xx < w * .30) | (xx > w * .80)) & (rgb[..., 0] > rgb[..., 2] * 1.6)
a = np.where(floor_glow, 0, a)
a = np.asarray(Image.fromarray(a.astype(np.uint8)).filter(ImageFilter.GaussianBlur(.7))).astype(np.float32)
clean = np.dstack([rgb, a]).astype(np.uint8)

# 4) split: body column (with shoulders and the front tassels) and the wings on each side, feathered seams
bx0, bx1 = int(w * .53), int(w * .71)        # body column in the canvas (the figure stands right of centre)
feather = int(w * .03)
x = np.arange(w)[None, :].repeat(h, 0).astype(np.float32)
body_m = np.clip(np.minimum((x - (bx0 - feather)) / feather, ((bx1 + feather) - x) / feather), 0, 1)
left_m = np.clip(((bx0 + feather * .5) - x) / feather, 0, 1)
right_m = np.clip((x - (bx1 - feather * .5)) / feather, 0, 1)
for name, m in (('guardian_body', body_m), ('guardian_wing_l', left_m), ('guardian_wing_r', right_m)):
    part = clean.copy()
    part[..., 3] = (clean[..., 3].astype(np.float32) * m).astype(np.uint8)
    Image.fromarray(part, 'RGBA').save(os.path.join(d, name + '.png'))
    print('wrote', name, part.shape[1], part.shape[0])
print('canvas', w, h, 'body column', bx0, bx1)
