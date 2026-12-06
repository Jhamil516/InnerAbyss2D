"""Copies Codex's redesigned ending keyframes into Resources (originals in 09_docs are never modified).

Source : 09_docs/Final_Endings_Redesign/{Cero_Ending/C1..C7, Kael_Ending/K1..K8}.png  (RGB, 1672 x 941)
Output : Assets/_InnerAbyss2D/Resources/Cinematics/Finales/{C1..C7,K1..K8}.png

Technical adaptations only (the composition is not touched):
- one row is trimmed from the top (941 -> 940 px) so both sides are multiples of 4: the plates then compress to BC7
  (EndingPlateImportRules) instead of staying uncompressed;
- C4 carries a flat 122 px band at the bottom (no picture in it): the copy keeps the 816 rows of picture above it;
- close-ups (Crops/): regions of the keyframes with a soft elliptical alpha edge, so a close-up over the world reads as
  a vignette and never as a pasted rectangle (uv regions, origin bottom-left, as FinalEnding2D names them).
Run with the isolated tools venv:  <venv>/Scripts/python.exe -I prepare_ending_plates.py
"""
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[4]
SRC = ROOT / '09_docs/Final_Endings_Redesign'
OUT = ROOT / 'Assets/_InnerAbyss2D/Resources/Cinematics/Finales'
OUT.mkdir(parents=True, exist_ok=True)


def flat_bottom_rows(a):
    n = 0
    for r in range(a.shape[0] - 1, -1, -1):
        if a[r].astype(float).std(axis=0).mean() < 4:
            n += 1
        else:
            break
    return n


for folder, names in (('Cero_Ending', [f'C{i}' for i in range(1, 8)]), ('Kael_Ending', [f'K{i}' for i in range(1, 9)])):
    for name in names:
        im = Image.open(SRC / folder / (name + '.png')).convert('RGB')
        a = np.asarray(im)
        band = flat_bottom_rows(a)
        top = 1 if band == 0 else 0
        bottom = im.height - band
        h = (bottom - top) // 4 * 4
        out = im.crop((0, top, im.width - im.width % 4, top + h))
        out.save(OUT / (name + '.png'), optimize=True)
        print(f'{name}: {im.size} -> {out.size}  (flat bottom band {band} px)')


CROPS = {   # name: (keyframe, u, v, width, height) in uv of the copied keyframe (origin bottom-left)
    'C1_kael': ('C1', .40, .40, .30, .52), 'C1_pair': ('C1', .06, .10, .66, .84), 'C1_memory': ('C1', .36, .08, .34, .86),
    'K1_kael': ('K1', .58, .45, .32, .53), 'K2_hands': ('K2', .28, .34, .36, .34), 'K3_kael': ('K3', .52, .38, .32, .52),
    'K4_face': ('K4', .44, .50, .32, .48), 'K4_chest': ('K4', .58, .42, .28, .44), 'K5_kael': ('K5', .34, .38, .32, .50),
}
(OUT / 'Crops').mkdir(exist_ok=True)
for name, (key, u, v, cw, ch) in CROPS.items():
    im = Image.open(OUT / (key + '.png')).convert('RGB')
    W, H = im.size
    x0, x1 = round(u * W), round((u + cw) * W)
    y1, y0 = H - round(v * H), H - round((v + ch) * H)
    w, h = (x1 - x0) // 4 * 4, (y1 - y0) // 4 * 4
    crop = np.asarray(im.crop((x0, y0, x0 + w, y0 + h))).astype(np.float32)
    yy, xx = np.mgrid[0:h, 0:w]
    r = np.sqrt(((xx + .5) / w * 2 - 1) ** 2 + ((yy + .5) / h * 2 - 1) ** 2)
    k = np.clip((1.0 - r) / .32, 0, 1)
    a = (k * k * (3 - 2 * k) * 255).astype(np.uint8)
    rgba = np.dstack([crop.astype(np.uint8), a])
    Image.fromarray(rgba, 'RGBA').save(OUT / 'Crops' / (name + '.png'), optimize=True)
    print(f'crop {name}: {w}x{h} from {key}')
