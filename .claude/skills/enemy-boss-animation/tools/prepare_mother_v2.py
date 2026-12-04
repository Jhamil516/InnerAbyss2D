"""Prepares the Spore Mother articulated rig (Act II boss) from Codex's 48 production PNGs.

Source : 09_docs/Boss_Act2_Redesign/Production_Assets/ (never modified)
Output : Assets/_InnerAbyss2D/Resources/Npcs/Village/act2/boss_v2/*.png + mother_rig.json

Per piece: crop the empty margins, resample to ~DENSITY px per world unit (the size it is actually seen at, so no
shimmer when drawn smaller and a much lighter repository), and for root/tentacle segments feather the open tube
mouth at the entry end (it hides under the previous segment; Quality_Report.md: "bocas abiertas" at the joints).

Layout: Codex's composition (Animation_References/assemble_previews.py, 1600x1300 canvas) at K px per unit, anchored
so the two side nodules fall on the existing hitboxes (Upper body (0, 4.3) + (+-1.75, -0.55)); the lower nodule keeps
its hitbox at Roots (0, 0.95). Pivots: petal stem tips, segment entries, crown and torso bases, nodule centres.
Run with the isolated tools venv:  <venv>/Scripts/python.exe -I prepare_mother_v2.py
"""
import json
import math
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[4]
SRC = ROOT / '09_docs/Boss_Act2_Redesign/Production_Assets'
OUT = ROOT / 'Assets/_InnerAbyss2D/Resources/Npcs/Village/act2/boss_v2'
K = 124.0          # composition px per world unit
DENSITY = 160.0    # texture px per world unit
UPPER_Y = 4.3      # Upper body origin above the floor
SIDE_NODULE_Y = 3.75


def comp_to_world(cx, cy):
    return (cx - 800.0) / K, SIDE_NODULE_Y + (700.0 - cy) / K


def load(rel):
    return Image.open(SRC / rel).convert('RGBA')


def crop(im, pad=6):
    a = im.split()[3].point(lambda v: 255 if v > 6 else 0)
    l, t, r, b = a.getbbox()
    l, t = max(0, l - pad), max(0, t - pad)
    r, b = min(im.width, r + pad), min(im.height, b + pad)
    return im.crop((l, t, r, b)), (l, t)


def feather_ends(im, entry, exit_):
    """Alpha ramps over the open tube mouths: the entry fades under the parent segment, the exit fades away over the
    child segment drawn beneath it (Quality_Report.md: open mouths and seams at the joints). Fractions of the length."""
    im = im.copy()
    px = im.load()
    a = im.split()[3]
    l, t, r, b = a.point(lambda v: 255 if v > 24 else 0).getbbox()
    n = r - l
    for x in range(im.width):
        k = 1.0
        if entry > 0:
            k = min(k, max(0.0, (x - l) / max(1, n * entry)))
        if exit_ > 0:
            k = min(k, max(0.0, (r - 1 - x) / max(1, n * exit_)))
        if k >= 1.0:
            continue
        k = k * k * (3 - 2 * k)
        for y in range(im.height):
            c = px[x, y]
            if c[3]:
                px[x, y] = (c[0], c[1], c[2], int(c[3] * k))
    return im


def fade_below(im, pivot_row, units_per_px, pivot_world_y, top, bottom):
    """Roots sink into the floor: alpha fades from world y=top to y=bottom (below the floor line)."""
    im = im.copy()
    px = im.load()
    for y in range(im.height):
        wy = pivot_world_y - (y - pivot_row) * units_per_px
        if wy >= top:
            continue
        k = max(0.0, min(1.0, (wy - bottom) / (top - bottom)))
        k = k * k * (3 - 2 * k)
        for x in range(im.width):
            c = px[x, y]
            if c[3]:
                px[x, y] = (c[0], c[1], c[2], int(c[3] * k))
    return im


def stem_tip(im):
    """Lowest part of a petal: centroid of the opaque pixels in the bottom 3 % of its content (canvas px, y down)."""
    a = im.split()[3]
    l, t, r, b = a.point(lambda v: 255 if v > 64 else 0).getbbox()
    band = max(2, int((b - t) * .03))
    xs = [x for y in range(b - band, b) for x in range(l, r) if a.getpixel((x, y)) > 64]
    return (sum(xs) / len(xs), b - band * .5) if xs else ((l + r) / 2, b)


def entry_point(im):
    """Entry of a horizontal segment: vertical centre of the opaque column a little inside its left edge."""
    a = im.split()[3]
    l, t, r, b = a.point(lambda v: 255 if v > 64 else 0).getbbox()
    x = l + int((r - l) * .06)
    ys = [y for y in range(im.height) if a.getpixel((x, y)) > 64]
    return x, (sum(ys) / len(ys)) if ys else (t + b) / 2


parts = []
written = set()


def export(name, im, world_w):
    """Resample to DENSITY px/unit for a sprite seen world_w units wide."""
    target = max(32, min(im.width, int(round(world_w * DENSITY))))
    s = target / im.width
    out = im.resize((target, max(1, int(round(im.height * s)))), Image.Resampling.LANCZOS)
    if name not in written:
        out.save(OUT / (name + '.png'), optimize=True)
        written.add(name)
    return out


def place(pid, rel, file, center, comp_w, angle=0.0, anchor=(.5, .5), pivot_canvas=None, parent='upper', order=0, role=None,
          sink=False):
    """A piece placed like assemble_previews.place(); its pivot is pivot_canvas (canvas px, y down)."""
    src = load(rel)
    W, H = src.size
    s = comp_w / W                                      # composition px per canvas px
    if pivot_canvas is None:
        pivot_canvas = (anchor[0] * W, anchor[1] * H)
    # composition point of the pivot (rotation about the composition anchor, counter-clockwise on screen)
    dx = (pivot_canvas[0] - anchor[0] * W) * s
    dy = (pivot_canvas[1] - anchor[1] * H) * s
    th = math.radians(angle)
    rx = dx * math.cos(th) + dy * math.sin(th)
    ry = -dx * math.sin(th) + dy * math.cos(th)
    wx, wy = comp_to_world(center[0] + rx, center[1] + ry)
    cropped, (ox, oy) = crop(src)
    if sink:
        cropped = fade_below(cropped, pivot_canvas[1] - oy, s / K, wy, -.15, -.85)
    export(file, cropped, cropped.width * s / K)
    if parent == 'upper':
        wy -= UPPER_Y
    parts.append({'id': pid, 'file': file, 'parent': parent, 'x': round(wx, 4), 'y': round(wy, 4),
                  'pivotX': round((pivot_canvas[0] - ox) / cropped.width, 4),
                  'pivotY': round(1.0 - (pivot_canvas[1] - oy) / cropped.height, 4),
                  'height': round(cropped.height * s / K, 4), 'rot': angle, 'order': order, 'role': role or pid})


# ------------------------------------------------------------------ body
place('posterior', 'Body/Cuerpo_Posterior.png', 'posterior', (800, 652), 630, pivot_canvas=(768, 1024 * .72), order=2)
petals = [('Superior_Izquierdo', (720, 670), 360, 10, 4), ('Superior_Derecho', (880, 670), 360, -10, 4),
          ('Lateral_Izquierdo', (690, 750), 430, -8, 3), ('Lateral_Derecho', (910, 750), 430, 8, 3),
          ('Inferior_Izquierdo', (770, 790), 300, 22, 5), ('Inferior_Derecho', (830, 790), 300, -22, 5)]
for i, (name, center, w, ang, order) in enumerate(petals):
    key = name.lower()
    place(f'petal_{i}', f'Petals/Petalo_{name}.png', 'petal_' + key, center, w, ang, (.5, .94),
          stem_tip(load(f'Petals/Petalo_{name}.png')), order=order, role='petal')
    place(f'petal_{i}_w', f'Phase_2_Variants/Petalo_{name}_Marchito.png', 'petal_' + key + '_withered', center, w, ang, (.5, .94),
          stem_tip(load(f'Phase_2_Variants/Petalo_{name}_Marchito.png')), order=order, role='petal_variant')
place('torso', 'Body/Torso_Receptaculo.png', 'torso', (800, 744), 430, pivot_canvas=(512, 1536 * .62), order=6)
place('core', 'Body/Nucleo_Cian.png', 'core', (800, 755), 160, order=7)
place('core_w', 'Phase_2_Variants/Nucleo_Cian_Infectado.png', 'core_infected', (800, 755), 160, order=7, role='core_variant')
place('core_glow', 'Damage_Overlays/Brillo_Nucleo_Cian.png', 'core_glow', (800, 752), 175, order=8, role='overlay')
place('base', 'Roots/Base_Anclada.png', 'base', (800, 1055), 1100, pivot_canvas=(895, 878 * .70), parent='roots', order=9, sink=True)
place('base_w', 'Phase_2_Variants/Base_Anclada_Infectada.png', 'base_infected', (800, 1055), 1100, pivot_canvas=(895.5, 878 * .70),
      parent='roots', order=9, role='base_variant', sink=True)
place('crown', 'Body/Corona_Estambres.png', 'crown', (800, 290), 300, pivot_canvas=(768, 1024 * .93), order=10)
FACES = ['Neutral', 'Preparacion', 'Ataque', 'Dolor', 'Furia', 'Infeccion', 'Agotamiento', 'Derrota']
for f in FACES:
    place('face_' + f.lower(), f'Face/Rostro_{f}.png', 'face_' + f.lower(), (800, 466), 435, pivot_canvas=(744, 1057 * .62),
          order=11, role='face')

# ------------------------------------------------------------------ chains (roots on the floor, tentacles)
chains = []


def segment(rel, file, i, s):
    src = load(rel)
    cropped, (ox, oy) = crop(src)
    cropped = feather_ends(cropped, .10 if i == 0 else .08, .14 if i < 2 else 0)
    ex, ey = entry_point(src)
    export(file, cropped, cropped.width * s / K)
    return {'file': file, 'pivotX': round((ex - ox) / cropped.width, 4), 'pivotY': round(1 - (ey - oy) / cropped.height, 4),
            'height': round(cropped.height * s / K, 4), '_ex': ex * s / K, '_ey': (src.height / 2 - ey) * s / K}


def chain(cid, kind, start, direction, width, order, droop=0.0):
    names = ('Proximal', 'Intermedia', 'Punta')
    segs = []
    for i, n in enumerate(names):
        rel = f'Roots/Raiz_{n}.png' if kind == 'root' else f'Tentacles/Tentaculo_{n}.png'
        s = width / load(rel).width
        seg = segment(rel, f'{kind}_{n.lower()}', i, s)
        if kind == 'root':
            v = segment(f'Phase_2_Variants/Raiz_{n}_Infectada.png', f'{kind}_{n.lower()}_infected', i, s)
            seg['variant'], seg['variantPivotX'], seg['variantPivotY'], seg['variantHeight'] = v['file'], v['pivotX'], v['pivotY'], v['height']
        segs.append(seg)
    # assemble_previews.chain(): each segment starts 0.69 widths after the previous one, 17 px lower (at width 205)
    w = width / K
    for i, seg in enumerate(segs):
        if i == 0:
            seg['x'], seg['y'] = round(seg['_ex'], 4), round(seg['_ey'], 4)
        else:
            prev = segs[i - 1]
            seg['x'] = round(.69 * w + seg['_ex'] - prev['_ex'], 4)
            seg['y'] = round(-17.0 / 205.0 * w + seg['_ey'] - prev['_ey'], 4)
    for seg in segs:
        del seg['_ex'], seg['_ey']
    sx, sy = comp_to_world(*start)
    chains.append({'id': cid, 'kind': kind, 'x': round(sx, 4), 'y': round(sy, 4), 'dir': direction, 'order': order,
                   'droop': droop, 'segments': segs})


# root branches rest on the floor (their start lowered from the composition's 1035 so the tips reach the ground)
chain('root_l', 'root', (420, 1112), -1, 205, 0, droop=4.0)
chain('root_r', 'root', (1180, 1112), 1, 205, 0, droop=4.0)
chain('tentacle_ul', 'tentacle', (610, 910), -1, 175, 1)
chain('tentacle_ur', 'tentacle', (990, 910), 1, 175, 1)
chain('tentacle_ll', 'tentacle', (650, 1000), -1, 135, 1)
chain('tentacle_lr', 'tentacle', (950, 1000), 1, 135, 1)

# ------------------------------------------------------------------ nodules (four states, one art for the three)
NODULE_W = 2.0
for state in ('Cerrado', 'Abierto', 'Danado', 'Destruido'):
    export('nodule_' + state.lower(), load(f'Nodules/Nodulo_{state}.png'), NODULE_W)   # shared 1024 canvas registration
export('nodule_crack', load('Damage_Overlays/Grieta_Nodulo.png'), NODULE_W * 724 / 1024)
export('petal_tear', crop(load('Damage_Overlays/Desgarro_Petalo.png'))[0], 2.2)
for name, w in (('Espora_Proyectil', 1.1), ('Impacto_Nodulo', 2.2), ('Nube_Toxica', 3.4), ('Restos_Petalo', 1.4)):
    export('fx_' + name.lower(), crop(load('VFX/' + name + '.png'))[0], w)

nodules = [{'id': 'nodule_left', 'parent': 'upper', 'x': -1.75, 'y': -.55}, {'id': 'nodule_right', 'parent': 'upper', 'x': 1.75, 'y': -.55},
           {'id': 'nodule_lower', 'parent': 'roots', 'x': 0.0, 'y': .95}]
rig = {'source': '09_docs/Boss_Act2_Redesign/Production_Assets', 'compositionPxPerUnit': K, 'texturePxPerUnit': DENSITY,
       'upperY': UPPER_Y, 'noduleCanvas': NODULE_W, 'parts': parts, 'chains': chains, 'nodules': nodules}
with open(OUT / 'mother_rig.json', 'w', encoding='utf-8') as fh:
    json.dump(rig, fh, indent=1)
print('textures', len(written), 'parts', len(parts), 'chains', len(chains))
