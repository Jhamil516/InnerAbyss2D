"""Cut village pieces out of the user's three Aldea del Flujo concept images (rembg IS-Net + cleanup).
usage: python village_cut.py <src dir with v1..v3.png> <out dir> [name ...]"""
import os, sys
import numpy as np
from PIL import Image, ImageFilter
from rembg import remove, new_session
from scipy import ndimage

src, out = sys.argv[1], sys.argv[2]
only = set(sys.argv[3:])
os.makedirs(out, exist_ok=True)

# name: (image, box, mode) — mode 'object' = salient cutout; 'layer' = soft-edged backdrop strip
PIECES = {
    'home_leaf':      (1, (68, 196, 398, 470), 'object'),
    'home_pod':       (3, (10, 108, 336, 436), 'object'),
    'heart_tree':     (1, (760, 130, 1185, 480), 'object'),
    'shrine_petals':  (2, (628, 272, 1122, 640), 'object'),
    'lily_big':       (3, (140, 430, 345, 610), 'object:u2net'),
    'lily_tall':      (3, (690, 360, 870, 520), 'object:u2net'),
    'mushroom_glow':  (1, (1520, 552, 1672, 728), 'object:u2net'),
    'sanctuary_arch': (3, (1090, 70, 1385, 510), 'object:u2net'),
    'far_terraces':   (3, (540, 150, 1110, 470), 'layer'),
    'far_plaza':      (2, (420, 110, 1310, 430), 'layer'),
}

sessions = {}
def session_for(model):
    if model not in sessions: sessions[model] = new_session(model)
    return sessions[model]
for name, (idx, box, mode) in PIECES.items():
    if only and name not in only: continue
    im = Image.open(os.path.join(src, f'v{idx}.png')).convert('RGB').crop(box)
    if mode == 'layer':
        # distant backdrop: keep the painting, feather every edge so it melts into the cave darkness
        a = np.ones((im.height, im.width), np.float32)
        ramp = 60
        for axis, n in ((0, im.height), (1, im.width)):
            r = np.minimum(np.arange(n), np.arange(n)[::-1]) / ramp
            r = np.clip(r, 0, 1) ** 1.5
            a *= r[:, None] if axis == 0 else r[None, :]
        rgba = np.dstack([np.asarray(im), (a * 255).astype(np.uint8)])
        Image.fromarray(rgba, 'RGBA').save(os.path.join(out, name + '.png'))
        print(name, rgba.shape); continue
    model = mode.split(':')[1] if ':' in mode else 'isnet-general-use'
    cut = np.asarray(remove(im, session=session_for(model), post_process_mask=True)).copy()
    alpha = cut[..., 3].astype(np.float32)
    solid = alpha > 40
    lab, n = ndimage.label(solid)
    if n:
        sizes = ndimage.sum(solid, lab, range(1, n + 1))
        keep = np.isin(lab, [i + 1 for i, s in enumerate(sizes) if s > sizes.max() * .03])
        alpha = np.where(ndimage.binary_dilation(keep, iterations=2), alpha, 0)
        # windows, doorways and figures inside a building are part of it: fill enclosed holes
        filled = ndimage.binary_fill_holes(alpha > 40)
        alpha = np.where(filled & (alpha < 200), 255, alpha)
        cut[..., :3] = np.asarray(im)    # original colours everywhere (the mask only decides alpha)
    cut[..., 3] = alpha.astype(np.uint8)
    ys, xs = np.nonzero(cut[..., 3] > 10)
    cut = cut[max(0, ys.min() - 3):ys.max() + 4, max(0, xs.min() - 3):xs.max() + 4]
    Image.fromarray(cut, 'RGBA').save(os.path.join(out, name + '.png'))
    print(name, cut.shape)

# contact sheet on a dark cave colour for review
files = [f for f in sorted(os.listdir(out)) if f.endswith('.png') and not f.startswith('_')]
cells = []
for f in files:
    p = Image.open(os.path.join(out, f)); p.thumbnail((380, 300))
    bg = Image.new('RGBA', (390, 320), (34, 12, 20, 255)); bg.alpha_composite(p, ((390 - p.width) // 2, (320 - p.height) // 2))
    cells.append(bg)
cols = 4; rows = (len(cells) + cols - 1) // cols
sheet = Image.new('RGBA', (cols * 390, rows * 320), (0, 0, 0, 255))
for i, c in enumerate(cells): sheet.paste(c, ((i % cols) * 390, (i // cols) * 320))
sheet.save(os.path.join(out, '_sheet.png'))
print('sheet', files)
