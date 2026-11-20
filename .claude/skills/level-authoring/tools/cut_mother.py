"""Cuts the Madre de las Esporas rig parts out of 09_docs/Acto_2/ACTO2_Madre_Esporas_Rig_Concept.png.
The sheet is a single 1536x1024 illustration on a dark panel (no layers): parts are separated by colour
distance to the panel background, the largest connected blobs inside each box are kept, and the dark
fringe is removed (un-blending against the background colour).
usage: python cut_mother.py <sheet.png> <outdir> [previewdir]"""
import sys, os
import numpy as np
from PIL import Image
from scipy import ndimage

sheet, out = sys.argv[1], sys.argv[2]
preview = sys.argv[3] if len(sys.argv) > 3 else None
os.makedirs(out, exist_ok=True)
im = np.asarray(Image.open(sheet).convert('RGB')).astype(np.float32)
BG = np.array([27, 22, 28], np.float32)

# name: (x0, y0, x1, y1, blobs kept)
PARTS = {
    'body':       (650, 95, 842, 228, 1),
    'crown':      (866, 95, 1034, 218, 1),
    'nodule_a':   (1052, 122, 1094, 198, 1),
    'nodule_b':   (1100, 112, 1144, 190, 1),
    'nodule_c':   (1150, 122, 1194, 198, 1),
    'petal_1':    (632, 268, 724, 386, 1),
    'petal_2':    (732, 268, 806, 386, 1),
    'petal_3':    (803, 268, 892, 386, 1),
    'petal_4':    (895, 268, 974, 386, 1),
    'petal_5':    (974, 268, 1080, 386, 1),
    'petal_6':    (1095, 268, 1202, 386, 1),
    'roots':      (628, 402, 862, 522, 2),
    'tentacle_1': (874, 410, 952, 520, 1),
    'tentacle_2': (918, 418, 1012, 500, 1),
    'tentacle_3': (967, 440, 1032, 512, 1),
    'tentacle_4': (1005, 460, 1056, 512, 1),
    'pod_a':      (1072, 418, 1124, 502, 1),
    'pod_b':      (1135, 410, 1176, 462, 1),
    'pod_c':      (1118, 440, 1162, 510, 1),
    'pod_d':      (1168, 438, 1200, 486, 1),
}

for name, (x0, y0, x1, y1, keep) in PARTS.items():
    crop = im[y0:y1, x0:x1]
    dist = np.sqrt(((crop - BG) ** 2).sum(axis=2))
    alpha = np.clip((dist - 14.0) / 46.0, 0.0, 1.0)
    core = dist > 30.0
    lab, n = ndimage.label(core)
    if n == 0:
        print('skip', name); continue
    sizes = ndimage.sum(core, lab, range(1, n + 1))
    order = np.argsort(sizes)[::-1][:keep]
    mask = np.isin(lab, order + 1)
    mask = ndimage.binary_dilation(mask, iterations=3)
    mask = ndimage.binary_fill_holes(mask)
    alpha = alpha * mask
    alpha = ndimage.gaussian_filter(alpha, 0.5) * mask
    a = np.clip(alpha, 1e-3, 1.0)[..., None]
    rgb = np.clip((crop - (1.0 - a) * BG) / a, 0, 255)
    rgba = np.concatenate([rgb, alpha[..., None] * 255.0], axis=2).astype(np.uint8)
    ys, xs = np.where(alpha > 0.02)
    rgba = rgba[max(0, ys.min() - 2):ys.max() + 3, max(0, xs.min() - 2):xs.max() + 3]
    img = Image.fromarray(rgba, 'RGBA')
    img = img.resize((img.width * 2, img.height * 2), Image.LANCZOS)   # smoother filtering at boss scale
    img.save(os.path.join(out, f'mother_{name}.png'))
    print(name, img.size)

if preview:
    files = sorted(f for f in os.listdir(out) if f.endswith('.png'))
    tiles = [Image.open(os.path.join(out, f)) for f in files]
    W = sum(t.width for t in tiles) + 10 * len(tiles)
    H = max(t.height for t in tiles)
    sheet_img = Image.new('RGBA', (W, H), (110, 120, 110, 255))
    x = 0
    for t in tiles:
        sheet_img.alpha_composite(t, (x, 0)); x += t.width + 10
    sheet_img.save(os.path.join(preview, 'preview.png'))
