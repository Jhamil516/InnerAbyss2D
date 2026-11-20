"""Edge finishing for the village pieces: close small holes, feather alpha (no stair-stepped cut
edges when scaled up) and fade any border where the crop box cut through the painting.
usage: python village_finish.py <cut dir> <Resources/Npcs/Village dir>"""
import os, sys
import numpy as np
from PIL import Image
from scipy import ndimage

src, dst = sys.argv[1], sys.argv[2]
MAP = {'home_leaf': 'home_leaf', 'home_pod': 'home_pod', 'heart_tree': 'heart_tree', 'shrine_petals': 'shrine_petals',
       'sanctuary_arch': 'banner', 'mushroom_glow': 'mushroom_glow'}
CLOSE = {'shrine_petals': 6, 'heart_tree': 3, 'home_leaf': 3}

for a, b in MAP.items():
    im = np.asarray(Image.open(os.path.join(src, a + '.png')).convert('RGBA')).astype(np.float32)
    alpha = im[..., 3] / 255.0
    solid = alpha > .2
    k = CLOSE.get(a, 1)
    solid = ndimage.binary_closing(solid, iterations=k)
    solid = ndimage.binary_fill_holes(solid)
    # keep partial alpha where the cutout had it (translucent petals), fill the closed gaps opaque
    alpha = np.where(solid, np.maximum(alpha, .98), 0.0)
    # soften the silhouette: slight inward erosion then a gaussian edge, removes the dark fringe too
    core = ndimage.binary_erosion(solid, iterations=1)
    soft = ndimage.gaussian_filter(core.astype(np.float32), 1.3)
    alpha = np.minimum(alpha, np.clip(soft * 1.25, 0, 1))
    # fade straight cuts where the painting touched the crop box
    h, w = alpha.shape
    ramp = 34.0
    for side in ('left', 'right', 'top', 'bottom'):
        edge = {'left': im[:, 2:7, 3], 'right': im[:, -7:-2, 3], 'top': im[2:7, :, 3], 'bottom': im[-7:-2, :, 3]}[side] / 255.0
        if (edge > .3).mean() < .01 or side == "bottom":   # floors stand on their bottom edge: keep it
            continue
        n = w if side in ('left', 'right') else h
        r = np.clip(np.arange(n) / ramp, 0, 1) ** 1.6
        if side == 'right' or side == 'bottom': r = r[::-1]
        alpha *= r[None, :] if side in ('left', 'right') else r[:, None]
    im[..., 3] = alpha * 255
    out = Image.fromarray(im.astype(np.uint8), 'RGBA')
    out.save(os.path.join(dst, b + '.png'))
    print(b, out.size)
