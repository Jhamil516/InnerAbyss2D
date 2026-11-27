"""Cuts 09_docs/final kael_ (the storyboards of the route of Kael, «El ciclo continúa») into cinematic plates.
Each plate: a storyboard panel, upscaled (Lanczos) with a light unsharp mask; «inset» plates (close-ups shown over the
world) also get feathered alpha edges. The new incubation capsule is turned into a silhouette (its creature is never
revealed). Panels are found by gutters (rows/columns of uniform light or dark pixels); a few merged strips use boxes.
usage: python cut_kael_ending.py <folder of final kael_> <out folder>"""
import os, sys, glob
import numpy as np
from PIL import Image, ImageFilter, ImageEnhance

src, out = sys.argv[1], sys.argv[2]
os.makedirs(out, exist_ok=True)
sheets = sorted(glob.glob(os.path.join(src, '*.png')))


def gutter_mask(a, axis, frac=.9):
    l = a.mean(axis=2)
    light, dark = l > 222, l < 30
    fl = light.mean(axis=1) if axis == 0 else light.mean(axis=0)
    fd = dark.mean(axis=1) if axis == 0 else dark.mean(axis=0)
    return (fl > frac) | (fd > frac)


def spans(mask, minlen=60):
    res, start = [], None
    for i, v in enumerate(mask):
        if not v and start is None: start = i
        if v and start is not None:
            if i - start >= minlen: res.append((start, i))
            start = None
    if start is not None and len(mask) - start >= minlen: res.append((start, len(mask)))
    return res


def panels(index):
    img = Image.open(sheets[index]).convert('RGB')
    a = np.asarray(img).astype(np.float32)
    boxes = []
    for (y0, y1) in spans(gutter_mask(a, 0)):
        for (x0, x1) in spans(gutter_mask(a[y0:y1], 1)):
            if x1 - x0 - 4 >= 80 and y1 - y0 - 4 >= 60: boxes.append((x0 + 2, y0 + 2, x1 - 2, y1 - 2))
    return img, boxes


cache = {}


def panel(index, k):
    if index not in cache: cache[index] = panels(index)
    img, boxes = cache[index]
    return img.crop(boxes[k - 1])


def sub(index, k, box):
    """A box inside a merged panel (relative to that panel)."""
    return panel(index, k).crop(box)


def finish(im, name, height=720, inset=False, silhouette=False):
    im = im.convert('RGB')
    s = height / im.height
    im = im.resize((max(1, round(im.width * s)), height), Image.LANCZOS)
    im = im.filter(ImageFilter.UnsharpMask(radius=2.2, percent=70, threshold=2))
    im = ImageEnhance.Contrast(im).enhance(1.04)
    if silhouette:
        a = np.asarray(im).astype(np.float32)
        h, w, _ = a.shape
        yy, xx = np.mgrid[0:h, 0:w]
        core = np.exp(-(((xx - w * .5) / (w * .16)) ** 2 + ((yy - h * .52) / (h * .26)) ** 2))
        lum = a.mean(axis=2, keepdims=True)
        dark = a * .28 + np.array([10, 40, 48]) * .4
        a = dark * (1 - core[..., None] * .55) + (lum * .2 + np.array([20, 70, 80])) * core[..., None] * .55
        im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2))
    if inset:
        w, h = im.size
        yy, xx = np.mgrid[0:h, 0:w]
        fx = np.clip(np.minimum(xx, w - 1 - xx) / (w * .12), 0, 1)
        fy = np.clip(np.minimum(yy, h - 1 - yy) / (h * .12), 0, 1)
        alpha = (fx * fy) ** .8
        im = im.convert('RGBA')
        im.putalpha(Image.fromarray((alpha * 255).astype(np.uint8)))
    im.save(os.path.join(out, name + '.png'))
    print(name, im.size)


# sheet indexes (sorted names): 0 collage, 1 lab disaster, 2 ruina y esperanza, 4 sacrificio -6, 5 sacrificio -8,
# 6 último viaje, 9 ocaso, 10 cielo carmesí, 11 montaje, 14 colapso ciudad, 16 último gesto
# ---- the encounter before the duel (route of Kael)
finish(sub(6, 9, (0, 0, 418, 165)), 'duel_arena_wide')
finish(sub(6, 9, (422, 0, 838, 165)), 'duel_faces')
finish(sub(6, 9, (843, 0, 1235, 165)), 'kael_close_core', inset=True)
finish(panel(5, 2), 'kael_resist')
finish(panel(5, 3), 'kael_veins')
finish(panel(10, 11), 'duel_clash')
finish(panel(10, 12), 'kael_lost_control')
finish(panel(10, 10), 'duel_standoff')
# ---- K1 la derrota de Cero
finish(panel(9, 3), 'k1_pain')
finish(panel(10, 13), 'k1_kael_fallen')
# ---- K2 el último encuentro
finish(sub(2, 1, (705, 0, 1025, 175)), 'k2_hold')
finish(sub(6, 9, (1240, 0, 1668, 165)), 'k2_memory_reach', inset=True)
finish(Image.open(sheets[16]), 'k2_last_gesture')
finish(panel(9, 6), 'k2_hands')
finish(panel(5, 6), 'k2_grip')
finish(panel(9, 9), 'k2_faces')
finish(panel(10, 14), 'k2_embrace')
# ---- K3 Cero desaparece
finish(panel(9, 12), 'k3_dissolve')
finish(panel(9, 8), 'k3_hands_part')
finish(panel(10, 29), 'k3_alone')
finish(panel(10, 30), 'k3_tear')
# ---- K4 la recuperación de la voluntad
finish(sub(2, 1, (1030, 0, 1350, 175)), 'k4_core')
finish(panel(10, 1), 'k4_serene', inset=True)
finish(panel(10, 3), 'k4_resolve', inset=True)
finish(panel(10, 4), 'k4_relief', inset=True)
# ---- K5 el sacrificio
finish(panel(10, 16), 'k5_nucleus')
finish(sub(2, 1, (1355, 0, 1668, 175)), 'k5_altar')
finish(panel(10, 17), 'k5_dome')
finish(panel(4, 14), 'k5_discharge')
finish(panel(4, 15), 'k5_storm')
finish(panel(5, 8), 'k5_dissolve')
finish(panel(10, 18), 'k5_purify')
finish(panel(10, 19), 'k5_purify_wide')
# ---- K6 el organismo se recupera
finish(panel(0, 16).crop((0, 0, 465, 205)), 'k6_heart_dawn')   # without the small figure at the foot
finish(panel(2, 8), 'k6_lily')
finish(panel(9, 27), 'k6_bloom')
# ---- K7 los científicos
finish(panel(1, 1), 'k7_lab_exterior')
finish(panel(5, 13), 'k7_monitors')
finish(panel(1, 3), 'k7_scientist')
finish(panel(10, 20), 'k7_capsule_room')
finish(panel(9, 15), 'k7_sample')
# ---- K8 el ciclo continúa: the new capsule, a silhouette and a core of light
finish(panel(1, 2).crop((150, 0, 420, 281)), 'k8_capsule', silhouette=True)
print('done')
