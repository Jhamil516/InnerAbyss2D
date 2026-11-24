"""Acto IV — Santuario del Pulso: export the production art delivered in 09_docs/Acto_4 into Resources.
  * sheets 7 (platforms / arches / columns), 8 (hearts, valves, pods, vents, flora, floor frames) and 9 (creatures) are RGBA
    with a saturated red/magenta matte fringe: the fringe is removed, each piece is cut by connected component and the
    chosen pieces are written with a name (pieces are numbered in reading order exactly as split_act4_sheet.py lists them);
  * images 1–6 (painted interiors of the Sanctuary) become feathered far backdrops (bg_1..bg_6, never matted);
  * the act4 terrain set (World/Terrain/*_act4) is the act3 set re-coloured to the rose tissue of the sheets (colour
    transfer in Lab: mean/std of a tissue sample of sheet 7).
The concept boards with text (El Núcleo, El Director, Lira…) are NOT used: references only, not canon (guion §0).
usage: <venv python> cut_act4.py"""
import glob, os
import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage
from skimage import color as skcolor

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..', '..'))
DOCS = os.path.join(ROOT, '09_docs', 'Acto_4')
RES = os.path.join(ROOT, 'Assets', '_InnerAbyss2D', 'Resources')
SHEET = lambda n: [f for f in glob.glob(os.path.join(DOCS, 'Imagen de ChatGPT*-%d.png' % n))][0]


def clean(path):
    im = np.asarray(Image.open(path).convert('RGBA')).astype(np.float32)
    rgb, a = im[..., :3], im[..., 3]
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    fringe = ((r > 170) & (g < 70) & (b < 90)) | ((r > 150) & (b > 150) & (g < 80))
    a = np.where(fringe, 0, a)
    a = np.where(a < 40, 0, a)
    solid = ndimage.binary_opening(a > 90, iterations=1)
    lab, n = ndimage.label(ndimage.binary_dilation(solid, iterations=2))
    a = np.where(lab > 0, a, 0)
    a = np.asarray(Image.fromarray(a.astype(np.uint8)).filter(ImageFilter.GaussianBlur(.6))).astype(np.float32)
    return rgb, a, lab


def pieces(path, min_area):
    rgb, a, lab = clean(path)
    out = []
    for i, sl in enumerate(ndimage.find_objects(lab)):
        if sl is None: continue
        mask = lab[sl] == i + 1
        if mask.sum() < min_area: continue
        piece = np.dstack([rgb[sl], np.where(mask, a[sl], 0)]).astype(np.uint8)
        p = Image.fromarray(piece, 'RGBA')
        pad = Image.new('RGBA', (p.width + 8, p.height + 8), (0, 0, 0, 0))
        pad.alpha_composite(p, (4, 4))
        out.append(pad)
    return out


def save(img, rel):
    dst = os.path.join(RES, rel + '.png')
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    img.save(dst)
    print('wrote', rel, img.size)


V = 'Npcs/Village/act4/'
NAMES7 = {26: 'plat_long', 27: 'plat_long_b', 30: 'plat_long_c', 2: 'plat_wide', 3: 'plat_mid', 4: 'plat_small', 5: 'plat_tiny',
          9: 'plat_bud', 15: 'bridge_arch_a', 16: 'bridge_arch_b', 14: 'bridge_arch_c', 17: 'arch_great', 21: 'arch_mid',
          23: 'arch_small', 32: 'pillar_a', 33: 'pillar_b', 38: 'pillar_c', 34: 'pillar_d', 19: 'wall_column_a', 20: 'wall_column_b',
          35: 'drip_a', 36: 'drip_b', 48: 'pad_a', 49: 'pad_b', 50: 'pad_c', 51: 'pad_d', 54: 'pad_e', 52: 'pod_cluster',
          55: 'bulb_sprout', 56: 'bulb_sprout_b', 11: 'slope_bud', 8: 'slope_long'}
NAMES8 = {1: 'heart_core', 2: 'heart_bud', 3: 'heart_cluster', 4: 'hanging_pods', 5: 'hanging_pods_b', 6: 'valve_great',
          10: 'valve_mid', 8: 'valve_small', 12: 'shrine_a', 13: 'shrine_b', 9: 'shrine_c', 11: 'orb_cluster', 7: 'orb',
          16: 'arch_vein_a', 17: 'arch_vein_b', 19: 'arch_vein_c', 15: 'plat_float', 18: 'plat_float_b', 20: 'plat_float_c',
          25: 'vessel_a', 24: 'vessel_b', 23: 'drip_curtain', 22: 'vent_steam', 26: 'vent_steam_b', 28: 'vent_small',
          30: 'glow_sprouts', 32: 'glow_pods', 34: 'glow_line', 31: 'glow_mushroom', 35: 'fronds_a', 36: 'fronds_b',
          40: 'frame_floor_a', 44: 'frame_floor_b', 43: 'frame_floor_c', 42: 'frame_floor_d', 41: 'frame_floor_e'}
NAMES9 = {1: 'drifter', 2: 'crawler', 3: 'echo', 4: 'defender', 5: 'sprout'}

for n, names, prefix, min_area in ((7, NAMES7, V, 2500), (8, NAMES8, V, 2500), (9, NAMES9, 'Enemies/act4/', 2500)):
    ps = pieces(SHEET(n), min_area)
    for idx, name in names.items():
        save(ps[idx - 1], prefix + name)

# far backdrops: the painted interiors, feathered (never matted)
for i in range(1, 7):
    im = Image.open(SHEET(i)).convert('RGBA')
    im = im.resize((1600, round(1600 * im.height / im.width)), Image.LANCZOS)
    w, h = im.size
    yy, xx = np.mgrid[0:h, 0:w]
    fx = np.clip(np.minimum(xx, w - 1 - xx) / (w * .1), 0, 1)
    fy = np.clip(np.minimum(yy, h - 1 - yy) / (h * .14), 0, 1)
    alpha = (np.minimum(fx, fy) ** 1.3 * 255).astype(np.uint8)
    im.putalpha(Image.fromarray(alpha).filter(ImageFilter.GaussianBlur(4)))
    save(im, V + 'bg_%d' % i)

# act4 terrain set: act3 textures re-coloured to the tissue of sheet 7 (Lab chroma transfer, own brightness kept, alpha kept)
ref = np.asarray(Image.open(SHEET(7)).convert('RGBA')).astype(np.float32) / 255.
sample = ref[640:690, 60:520]                       # the long floor piece (row of sheet 7)
sample = sample[sample[..., 3] > .9][:, :3]
ref_lab = skcolor.rgb2lab(sample.reshape(-1, 1, 3)).reshape(-1, 3)
rm, rs = ref_lab.mean(0), ref_lab.std(0) + 1e-6
T = os.path.join(RES, 'World', 'Terrain')
for f in sorted(glob.glob(os.path.join(T, '*_act3.png'))):
    if f.endswith('_n.png'): continue
    src = np.asarray(Image.open(f).convert('RGBA')).astype(np.float32) / 255.
    lab = skcolor.rgb2lab(src[..., :3])
    m = src[..., 3] > .05
    sm, ss = lab[m].mean(0), lab[m].std(0) + 1e-6
    # brightness stays the act3 texture's own (a deep mass stays dark), only the hue/chroma move to the rose tissue
    lab2 = lab.copy()
    lab2[..., 0] = np.clip(lab[..., 0] * 1.08, 0, 100)
    lab2[..., 1:] = (lab[..., 1:] - sm[1:]) / ss[1:] * (rs[1:] * .8) + rm[1:]
    out = np.clip(skcolor.lab2rgb(lab2), 0, 1)
    img = Image.fromarray((np.dstack([out, src[..., 3]]) * 255).astype(np.uint8), 'RGBA')
    dst = f.replace('_act3.png', '_act4.png')
    img.save(dst)
    print('terrain', os.path.basename(dst))
