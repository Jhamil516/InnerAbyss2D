"""Cuts the references of 09_docs/final kael into game resources (INNER ABYSS, Acto IV, ending «La creación»).
  - the 12 expressions of Kael (sheet 4, a 4×3 grid on a light background) → transparent busts (portraits / close-ups)
  - the poses of Kael (sheet 5, on white) → transparent pose cut-outs (connected components)
  - the two storyboards (sheets 1 and 2, panels separated by black gutters) → one plate per panel
  - the panorama of the devastated city (sheet 3) → a wide plate plus three depth layers (sky / city / foreground)
usage: python cut_final_kael.py <folder of 09_docs/final kael> <out folder>"""
import os, sys, glob
import numpy as np
from PIL import Image, ImageFilter

src, out = sys.argv[1], sys.argv[2]
files = sorted(glob.glob(os.path.join(src, '*.png')), key=lambda p: int(p.rsplit('-', 1)[1].split('.')[0]))
os.makedirs(out, exist_ok=True)


def bg_alpha(img, thresh=34, soft=18):
    """Alpha from the distance to the (light) background colour sampled at the corners."""
    a = np.asarray(img.convert('RGB')).astype(np.float32)
    h, w, _ = a.shape
    corners = np.concatenate([a[:8, :8].reshape(-1, 3), a[:8, -8:].reshape(-1, 3), a[-8:, :8].reshape(-1, 3), a[-8:, -8:].reshape(-1, 3)])
    bg = np.median(corners, axis=0)
    d = np.sqrt(((a - bg) ** 2).sum(axis=2))
    alpha = np.clip((d - thresh) / soft, 0, 1)
    al = Image.fromarray((alpha * 255).astype(np.uint8)).filter(ImageFilter.MedianFilter(3))
    return al, bg


def save_rgba(img, alpha, path, pad=6):
    rgba = img.convert('RGB').copy()
    rgba.putalpha(alpha)
    bbox = alpha.point(lambda v: 255 if v > 24 else 0).getbbox()
    if bbox:
        x0, y0, x1, y1 = bbox
        rgba = rgba.crop((max(0, x0 - pad), max(0, y0 - pad), min(rgba.width, x1 + pad), min(rgba.height, y1 + pad)))
    rgba.save(path)
    return rgba.size


# ------------------------------------------------------------------ expressions (4 × 3)
EXPR = ['amistad', 'determinacion', 'desconfianza', 'recuerdo',
        'preocupacion', 'tristeza', 'dolor', 'perdida_control',
        'ira_contenida', 'agotamiento', 'arrepentimiento', 'ultima_mirada']
sheet = Image.open(files[3]).convert('RGB')
W, H = sheet.size
cw, ch = W / 4, H / 3
os.makedirs(os.path.join(out, 'expressions'), exist_ok=True)
for i, name in enumerate(EXPR):
    c, r = i % 4, i // 4
    cell = sheet.crop((int(c * cw) + 4, int(r * ch) + 4, int((c + 1) * cw) - 4, int((r + 1) * ch) - 4))
    al, _ = bg_alpha(cell, 30, 20)
    print('expr', name, save_rgba(cell, al, os.path.join(out, 'expressions', name + '.png')))

# ------------------------------------------------------------------ poses (connected components on white)
poses = Image.open(files[4]).convert('RGB')
al, _ = bg_alpha(poses, 26, 20)
mask = np.asarray(al) > 40
big = Image.fromarray((mask * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(25))   # join a figure's parts (petals, sword)
m = np.asarray(big) > 0
# connected components (4-neighbour flood fill on a downscaled mask for speed)
sm = Image.fromarray((m * 255).astype(np.uint8)).resize((m.shape[1] // 4, m.shape[0] // 4), Image.NEAREST)
sa = np.asarray(sm) > 0
labels = np.zeros(sa.shape, np.int32)
n = 0
for y in range(sa.shape[0]):
    for x in range(sa.shape[1]):
        if sa[y, x] and labels[y, x] == 0:
            n += 1
            stack = [(y, x)]
            labels[y, x] = n
            while stack:
                cy, cx = stack.pop()
                for ny, nx in ((cy + 1, cx), (cy - 1, cx), (cy, cx + 1), (cy, cx - 1)):
                    if 0 <= ny < sa.shape[0] and 0 <= nx < sa.shape[1] and sa[ny, nx] and labels[ny, nx] == 0:
                        labels[ny, nx] = n
                        stack.append((ny, nx))
boxes = []
for k in range(1, n + 1):
    ys, xs = np.where(labels == k)
    if len(xs) < 400: continue
    boxes.append((xs.min() * 4, ys.min() * 4, (xs.max() + 1) * 4, (ys.max() + 1) * 4))
boxes.sort(key=lambda b: (round(b[1] / 300), b[0]))
os.makedirs(os.path.join(out, 'poses'), exist_ok=True)
for i, (x0, y0, x1, y1) in enumerate(boxes, 1):
    crop = poses.crop((x0, y0, x1, y1))
    a2 = al.crop((x0, y0, x1, y1))
    print('pose', i, save_rgba(crop, a2, os.path.join(out, 'poses', f'pose_{i:02d}.png')), (x0, y0, x1, y1))

# ------------------------------------------------------------------ storyboards (black gutters)


def gutters(arr, axis, dark=28, frac=.93, minrun=4):
    """Indices along `axis` whose whole line is (almost) black."""
    lum = arr.mean(axis=2)
    line = (lum < dark).mean(axis=1 - axis) if axis == 0 else (lum < dark).mean(axis=0)
    return line > frac


def split(arr, axis):
    g = gutters(arr, axis)
    spans, start = [], None
    for i, v in enumerate(g):
        if not v and start is None: start = i
        if v and start is not None:
            if i - start > 60: spans.append((start, i))
            start = None
    if start is not None and len(g) - start > 60: spans.append((start, len(g)))
    return spans


os.makedirs(os.path.join(out, 'plates'), exist_ok=True)
for sheet_i, prefix in ((0, 'sb1'), (1, 'sb2')):
    img = Image.open(files[sheet_i]).convert('RGB')
    arr = np.asarray(img).astype(np.float32)
    k = 0
    for (y0, y1) in split(arr, 0):
        band = arr[y0:y1]
        cols = split(band, 1) if True else []
        if not cols: cols = [(0, arr.shape[1])]
        for (x0, x1) in cols:
            k += 1
            panel = img.crop((x0 + 2, y0 + 2, x1 - 2, y1 - 2))
            panel.save(os.path.join(out, 'plates', f'{prefix}_{k:02d}.png'))
            print(prefix, k, panel.size, (x0, y0, x1, y1))

# ------------------------------------------------------------------ the panorama of the devastated city (three depth layers)
city = Image.open(files[2]).convert('RGB')
city.save(os.path.join(out, 'plates', 'city_panorama.png'))
cw_, chh = city.size
yy = np.linspace(0, 1, chh)[:, None] * np.ones((1, cw_))
for name, lo, hi in (('city_sky', 0.0, .42), ('city_mid', .30, .72), ('city_front', .62, 1.0)):
    a = np.clip(np.minimum((yy - lo) / .08 + 1, (hi - yy) / .08 + 1), 0, 1)
    if name == 'city_sky': a = np.clip((hi - yy) / .08 + 1, 0, 1)
    if name == 'city_front': a = np.clip((yy - lo) / .08 + 1, 0, 1)
    layer = city.copy()
    layer.putalpha(Image.fromarray((a * 255).astype(np.uint8)))
    layer.save(os.path.join(out, 'plates', name + '.png'))
print('done')
