"""Prepares the articulated Crimson Sentinel (Act I boss) from Codex's production package.

Source : 09_docs/Boss_Act1_Redesign/Production_Assets/ (+ sprite_data.json) — never modified
Output : Assets/_InnerAbyss2D/Resources/Enemies/v4/*.png + sentinel_rig.json

Every piece keeps its place on Codex's 1528 x 1018 alignment canvas (source_box) and its documented pivot. The canvas is
mapped exactly like the current game art (Enemies/v3, 4.4 u tall, centred on the boss root, bottom on the floor), so the
new rig stands where the old one did over the unchanged hurtbox. Localised, documented fixes on COPIES:
  * joints: the child segment's band past the joint fades out over its parent (hind/fore knee, ankle, pelvis->thorax),
    so the masked curve of the cut never shows as a line when the leg bends;
  * the three open plates of phase II: their hard mask boundaries get a soft edge (Quality_Report.md, item 2);
  * Green_Anomaly: the dark ambient halo of the generated cut-out is removed by luminance (Quality_Report.md, item 6).
Run with the isolated tools venv:  <venv>/Scripts/python.exe -I prepare_sentinel_v4.py
"""
import json
import math
from pathlib import Path

from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[4]
PKG = ROOT / '09_docs/Boss_Act1_Redesign'
OUT = ROOT / 'Assets/_InnerAbyss2D/Resources/Enemies/v4'
CANVAS_W, CANVAS_H = 1528, 1018
HEIGHT = 4.4                         # the current Sentinel art height (Enemies/v3), BossRigAnimator2D.HeightShell
PPU = CANVAS_H / HEIGHT

data = json.load(open(PKG / 'Production_Assets/sprite_data.json', encoding='utf-8'))
parts = data['parts']

# joint feathering: child piece -> (joint pivot in canvas px, band px)
JOINTS = {
    'Hind_Lower': ((617, 806), 26), 'Hind_Claws': ((611, 911), 18),
    'Fore_Lower': ((1138, 788), 26), 'Fore_Claws': ((1165, 920), 18),
    'Thorax_Base': ((790, 530), 30),
}
SOFT_EDGE = {'Open_Shoulder_Left': 7, 'Open_Chest_Right': 6, 'Open_Chest_Lower': 6}


def smooth(k):
    k = max(0.0, min(1.0, k))
    return k * k * (3 - 2 * k)


def feather_joint(im, box, joint, band):
    """Fade the pixels of the child lying past the joint, on the parent's side (direction joint -> child centroid)."""
    a = im.split()[3]
    w, h = im.size
    px = im.load()
    # centroid of the child's opaque pixels (canvas coordinates)
    sx = sy = n = 0
    for y in range(0, h, 2):
        for x in range(0, w, 2):
            if a.getpixel((x, y)) > 64:
                sx += x; sy += y; n += 1
    cx, cy = box[0] + sx / max(1, n), box[1] + sy / max(1, n)
    dx, dy = cx - joint[0], cy - joint[1]
    L = math.hypot(dx, dy) or 1.0
    dx, dy = dx / L, dy / L
    for y in range(h):
        for x in range(w):
            c = px[x, y]
            if not c[3]:
                continue
            s = (box[0] + x - joint[0]) * dx + (box[1] + y - joint[1]) * dy
            if s >= band * .35:
                continue
            k = smooth((s + band) / (band * 1.35))
            px[x, y] = (c[0], c[1], c[2], int(c[3] * k))
    return im


def soft_edge(im, radius):
    """Soft boundary for a hard mask: erode the alpha a little, blur it, keep the lower of the two."""
    a = im.split()[3]
    eroded = a.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(radius))
    out = im.copy()
    out.putalpha(Image.fromarray(__import__('numpy').minimum(__import__('numpy').array(a), __import__('numpy').array(eroded))))
    return out


def clean_halo(im):
    """Remove the dark ambient halo around the anomaly: dim pixels fade out by their brightness."""
    px = im.load()
    w, h = im.size
    for y in range(h):
        for x in range(w):
            r, g, b, al = px[x, y]
            if not al:
                continue
            v = max(r, g, b) / 255.0
            k = smooth((v - .16) / .26)
            px[x, y] = (r, g, b, int(al * k))
    return im


rig = []
for name, p in parts.items():
    src = Image.open(PKG / p['path']).convert('RGBA')
    im = src.copy()
    box = p['source_box']
    if name in JOINTS and box:
        im = feather_joint(im, box, *JOINTS[name])
    if name in SOFT_EDGE:
        im = soft_edge(im, SOFT_EDGE[name])
    if name == 'Green_Anomaly':
        im = clean_halo(im)
    file = name.lower()
    im.save(OUT / (file + '.png'), optimize=True)
    entry = {'name': name, 'file': file, 'parent': p['parent'], 'order': p['order'], 'phase': p['phase'],
             'pivotX': p['pivot_normalized'][0], 'pivotY': p['pivot_normalized'][1], 'height': round(src.height / PPU, 4)}
    if p.get('pivot_source_px'):
        jx, jy = p['pivot_source_px']
        entry['x'] = round((jx - CANVAS_W / 2) / PPU, 4)
        entry['y'] = round((CANVAS_H - jy) / PPU, 4)
    rig.append(entry)

meta = {'source': '09_docs/Boss_Act1_Redesign/Production_Assets', 'canvas': [CANVAS_W, CANVAS_H], 'pixelsPerUnit': round(PPU, 3),
        'height': HEIGHT, 'farHind': [-120 / PPU, 38 / PPU], 'farFore': [-135 / PPU, 52 / PPU], 'parts': rig}
with open(OUT / 'sentinel_rig.json', 'w', encoding='utf-8') as fh:
    json.dump(meta, fh, indent=1)
print('parts', len(rig), 'ppu', round(PPU, 2))
