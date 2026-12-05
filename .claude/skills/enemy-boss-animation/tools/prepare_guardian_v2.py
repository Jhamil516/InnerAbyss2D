"""Prepares the Threshold Guardian articulated rig (Act III boss) from Codex's production pieces.

Source : 09_docs/Boss_Act3_Redesign/Production_Assets/ (never modified)
Output : Assets/_InnerAbyss2D/Resources/Enemies/act3/guardian_v2/*.png + guardian_rig.json

Layout = Codex's own composition (Animation_References/build_package.py, preview()): every joint is placed exactly
where that script chains it, at K px per unit, with the feet on the floor. Only the canonical RIGHT side of each
limb pair is described; the rig mirrors it for the left side (a side group with scale.x = -1).
Per piece: crop the margins, resample to ~DENSITY px/unit, and fade the open tube mouth at the proximal end of the
limb segments (forearm, shin, foot, hand) — it lies under the parent segment, which is drawn on top.
Run with the isolated tools venv:  <venv>/Scripts/python.exe -I prepare_guardian_v2.py
"""
import json
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[4]
SRC = ROOT / '09_docs/Boss_Act3_Redesign/Production_Assets'
OUT = ROOT / 'Assets/_InnerAbyss2D/Resources/Enemies/act3/guardian_v2'
DENSITY = 180.0
FIGURE_HEIGHT = 3.4     # helmet crest to soles, close to the current 3.3 u body over its 1.1 x 2.6 hurtbox

written = {}


def load(rel):
    return Image.open(SRC / rel).convert('RGBA')


def fit(im, box):
    """PIL thumbnail size of im inside box (aspect kept), as build_package.load() does."""
    w, h = im.size
    s = min(box[0] / w, box[1] / h, 1.0)
    return max(1, round(w * s)), max(1, round(h * s))


def content_box(im, level=10):
    return im.split()[3].point(lambda v: 255 if v > level else 0).getbbox()


def feather_top(im, fraction):
    """Fade the proximal (top) end: the open tube mouth disappears under the parent segment."""
    im = im.copy()
    px = im.load()
    l, t, r, b = content_box(im, 24)
    span = max(1, int((b - t) * fraction))
    for y in range(t, min(im.height, t + span)):
        k = (y - t) / span
        k = k * k * (3 - 2 * k)
        for x in range(im.width):
            c = px[x, y]
            if c[3]:
                px[x, y] = (c[0], c[1], c[2], int(c[3] * k))
    return im


# ------------------------------------------------------------------ Codex's composition, recomputed
pieces = {}   # id -> dict(rel, comp_w, comp_h, left, top, mirror)


def link(pid, rel, start, size_box, base_uv, end_uv, mirror):
    im = load(rel)
    w, h = fit(im, size_box)
    bx, by = base_uv
    ex, ey = end_uv
    if mirror:
        bx, ex = 1 - bx, 1 - ex
    left = start[0] - bx * w
    top = start[1] - by * h
    pieces[pid] = dict(rel=rel, w=w, h=h, left=left, top=top, mirror=mirror, joint=start, base=base_uv)
    return left + ex * w, top + ey * h


def put(pid, rel, center, box, mirror=False, angle=0.0, pivot=(.5, .5)):
    im = load(rel)
    w, h = fit(im, box)
    pieces[pid] = dict(rel=rel, w=w, h=h, left=center[0] - w / 2, top=center[1] - h / 2, mirror=mirror, angle=angle,
                       joint=(center[0] + (pivot[0] - .5) * w, center[1] - (pivot[1] - .5) * h), base=(pivot[0], 1 - pivot[1]))


sign = 1
j = link('wing_root', 'Wings/Ala_Raiz.png', (800 + 108, 365), (230, 9999), (.05, .16), (.96, .38), False)
j = link('wing_mid', 'Wings/Ala_Membrana.png', j, (260, 9999), (.03, .12), (.98, .41), False)
link('wing_tip', 'Wings/Ala_Punta.png', j, (200, 9999), (.98, .20), (.02, .90), True)
link('wing_tip_damaged', 'Phase_2_Variants/Ala_Punta_Danada.png', j, (200, 9999), (.98, .20), (.02, .90), True)
k = link('thigh', 'Legs/Muslo.png', (800 + 59, 712), (9999, 180), (.85, .055), (.40, .975), True)
a = link('shin', 'Legs/Pierna_Inferior.png', k, (9999, 200), (.50, .03), (.47, .97), True)
link('foot', 'Legs/Pie.png', a, (9999, 76), (.82, .035), (.08, .91), True)
e = link('upper_arm', 'Arms/Brazo_Superior.png', (800 + 112, 393), (9999, 172), (.85, .065), (.50, .965), True)
w_ = link('forearm', 'Arms/Antebrazo.png', e, (9999, 169), (.73, .045), (.45, .97), True)
link('hand', 'Arms/Mano_Agarre.png', w_, (9999, 94), (.54, .025), (.50, .95), True)
put('pelvis', 'Body/Pelvis.png', (800, 775), (252, 280), pivot=(.5, .93))
put('torso', 'Body/Torso.png', (800, 502), (320, 416), pivot=(.5, .08))
put('shoulder_plate', 'Body/Placa_Hombro.png', (800 + 120, 408), (91, 72), angle=-8.0, pivot=(.30, .45))
put('head', 'Body/Cabeza_Casco.png', (800, 295), (205, 213), pivot=(.5, .10))
put('visor', 'Face/Visor_Rojo.png', (800, 305), (75, 51))
put('visor_p2', 'Phase_2_Variants/Visor_Fase_II.png', (800, 305), (75, 51))
put('core', 'Body/Nucleo_Rojo.png', (800, 393), (55, 61))
put('core_p2', 'Phase_2_Variants/Nucleo_Expuesto.png', (800, 393), (55, 61))
put('cracks', 'Damage_Overlays/Grietas_Torso.png', (800, 544), (225, 315))

# the floor: the lowest opaque pixel of the foot
foot = pieces['foot']
fim = load(foot['rel'])
fl, ft, fr, fb = content_box(fim, 40)
GROUND = foot['top'] + fb / fim.height * foot['h']
head = pieces['head']
him = load(head['rel'])
hl, ht, hr, hb = content_box(him, 40)
TOP = head['top'] + ht / him.height * head['h']
K = (GROUND - TOP) / FIGURE_HEIGHT


def world(p):
    return (p[0] - 800.0) / K, (GROUND - p[1]) / K


# ------------------------------------------------------------------ export each piece with its pivot (joint)
FEATHER = {'forearm': .10, 'shin': .08, 'foot': .16, 'hand': .10}
FILES = {'wing_root': 'wing_root', 'wing_mid': 'wing_membrane', 'wing_tip': 'wing_tip', 'wing_tip_damaged': 'wing_tip_damaged',
         'thigh': 'thigh', 'shin': 'shin', 'foot': 'foot', 'upper_arm': 'upper_arm', 'forearm': 'forearm', 'hand': 'hand',
         'pelvis': 'pelvis', 'torso': 'torso', 'shoulder_plate': 'shoulder_plate', 'head': 'head', 'visor': 'visor',
         'visor_p2': 'visor_p2', 'core': 'core', 'core_p2': 'core_p2', 'cracks': 'cracks'}
parts = {}
for pid, p in pieces.items():
    src = load(p['rel'])
    W, H = src.size
    cl, ct, cr, cb = content_box(src, 6)
    cl, ct = max(0, cl - 6), max(0, ct - 6)
    cr, cb = min(W, cr + 6), min(H, cb + 6)
    cropped = src.crop((cl, ct, cr, cb))
    if pid in FEATHER:
        cropped = feather_top(cropped, FEATHER[pid])
    # joint in source pixels (unmirrored art): base uv is top-left based
    bu, bv = p['base']
    jx, jy = bu * W, bv * H
    pivot = ((jx - cl) / cropped.width, 1 - (jy - ct) / cropped.height)
    scale = p['w'] / W                              # composition px per source px
    world_h = cropped.height * scale / K
    target = max(24, min(cropped.width, round(cropped.width * scale / K * DENSITY)))
    out = cropped.resize((target, max(1, round(cropped.height * target / cropped.width))), Image.Resampling.LANCZOS)
    out.save(OUT / (FILES[pid] + '.png'), optimize=True)
    wx, wy = world(p['joint'])
    parts[pid] = {'file': FILES[pid], 'x': round(wx, 4), 'y': round(wy, 4), 'pivotX': round(pivot[0], 4), 'pivotY': round(pivot[1], 4),
                  'height': round(world_h, 4), 'flipX': bool(p['mirror']), 'rot': p.get('angle', 0.0)}

# effects (Production_Assets/VFX): sizes are set in the rig; the slash arc keeps its painted aspect
for name, w in (('Arco_Corte', 2.6), ('Brillo_Guardia', 1.6), ('Carril_Ejecucion', 6.0), ('Estela_Desplazamiento', 2.4),
                ('Impacto_Rojo', 1.6), ('Marca_Caida', 1.8)):
    src = load('VFX/' + name + '.png')
    l, t, r, b = content_box(src, 4)
    c = src.crop((max(0, l - 4), max(0, t - 4), min(src.width, r + 4), min(src.height, b + 4)))
    target = max(24, min(c.width, round(w * DENSITY)))
    c.resize((target, max(1, round(c.height * target / c.width))), Image.Resampling.LANCZOS).save(OUT / ('fx_' + name.lower() + '.png'), optimize=True)

rig = {'source': '09_docs/Boss_Act3_Redesign/Production_Assets', 'compositionPxPerUnit': round(K, 3), 'texturePxPerUnit': DENSITY,
       'figureHeight': FIGURE_HEIGHT, 'parts': [dict(id=k, **v) for k, v in parts.items()]}
with open(OUT / 'guardian_rig.json', 'w', encoding='utf-8') as fh:
    json.dump(rig, fh, indent=1)
print('K', round(K, 2), 'ground', round(GROUND, 1), 'top', round(TOP, 1))
for k, v in parts.items():
    print(f"{k:18s} at ({v['x']:6.3f},{v['y']:6.3f}) pivot ({v['pivotX']:.3f},{v['pivotY']:.3f}) h {v['height']:.3f} flip {v['flipX']}")
