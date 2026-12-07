"""Prepares the articulated rigs of the five regional enemies of the Act III (Ciudad de Carne).

Source : 09_docs/Enemies_Act3_Redesign/Production_Assets/<Species>/*.png  (never modified)
         09_docs/Enemies_Act3_Redesign/build_package.py  (Codex's PARTS / PLACEMENT / DUPLICATES tables, read with ast)
Output : Assets/_InnerAbyss2D/Resources/Enemies/act3_rig/<rig>/<Part>.png   (+ _n via make_normals.py)
         Assets/_InnerAbyss2D/Resources/Enemies/act3_rig/enemy_rigs.json

Same layout rule as the Act I / II scripts: Codex's review composition (piece fitted into its PLACEMENT box and centred;
joint = suggested pivot, top-left based), joints exported in figure units (figure height 1, x = 0 at the centre, y = 0 at
the lowest opaque pixel of the base pieces). Codex's far-side limbs (DUPLICATES) become their own bones that reuse the
same texture ("src" in the JSON): no duplicated PNG. Technical fixes on the copies only; originals untouched.
Run with the isolated tools venv:  <venv>/Scripts/python.exe -I prepare_act3_enemy_rigs.py [--preview out.png]
"""
import ast
import importlib.util
import json
import sys
from pathlib import Path

from PIL import Image
import numpy as np

HERE = Path(__file__).resolve().parent
_spec = importlib.util.spec_from_file_location('act1', HERE / 'prepare_act1_enemy_rigs.py')
act1 = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(act1)

ROOT = Path(__file__).resolve().parents[4]
PKG = ROOT / '09_docs/Enemies_Act3_Redesign'
SRC = PKG / 'Production_Assets'
OUT = ROOT / 'Assets/_InnerAbyss2D/Resources/Enemies/act3_rig'
DENSITY = 230.0

SPECIES = {   # rig id: (Codex folder, world height of the current profile)
    'a3_fragment': ('Fragmento_Urbano', .95), 'a3_patroller': ('Patrullero_Inmunologico', 1.6),
    'a3_blade': ('Cuchilla_de_Tejido', 1.45), 'a3_nexus': ('Nexo_Infeccioso', 2.5),
    'a3_automaton': ('Automata_de_Contencion', 2.3),
}


def _codex_tables():
    tree = ast.parse((PKG / 'build_package.py').read_text(encoding='utf-8'))
    found = {}
    for node in tree.body:
        if isinstance(node, ast.Assign) and len(node.targets) == 1 and isinstance(node.targets[0], ast.Name):
            if node.targets[0].id in ('PARTS', 'PLACEMENT', 'DUPLICATES'):
                found[node.targets[0].id] = ast.literal_eval(node.value)
    return found['PARTS'], found['PLACEMENT'], found['DUPLICATES']


PARTS, PLACEMENT, DUPLICATES = _codex_tables()

# pieces left out of the rig (documented in the report)
EXCLUDE = {
    'a3_blade': {'Hoz_Derecha_Alternativa'},     # Codex's discarded alternative of the front sickle (never a third one)
}
KIND = {
    'a3_nexus': {'Herida_Interrupcion': 'wound'},          # shown only when the burst is broken
    'a3_automaton': {'Onda_Pisoton': 'stompwave'},         # shown only at the stomp's impact
}
FADES = {}
OFFSET = {}
PIVOT = {        # (rig, part) -> pivot override (top-left based)
    # the Cuchilla keeps Codex's deeply overlapped leg layout; each segment turns about its own (closed) top, which lies
    # inside the segment above it: the hip and the knees never open when they bend
    ('a3_blade', 'Muslo_Cercano'): (.85, .08), ('a3_blade', 'Muslo_Lejano'): (.75, .05),
    ('a3_blade', 'Pierna_Cercana'): (.30, .05), ('a3_blade', 'Pierna_Lejana'): (.15, .04),
    ('a3_blade', 'Pie_Cercano'): (.35, .08), ('a3_blade', 'Pie_Lejano'): (.30, .08),
    ('a3_automaton', 'Antebrazo'): (.65, .08), ('a3_automaton', 'Mano'): (.70, .07), ('a3_automaton', 'Muslo'): (.40, .07),
    ('a3_automaton', 'Pierna_Inferior'): (.45, .07), ('a3_automaton', 'Pie'): (.55, .07),
}
AUTO_CAPS = {}
FLIP = {
    'a3_fragment': {'Zarcillo_Caudal'},      # its open root end must enter the body (Codex drew it pointing away)
}
# Codex's limbs are tubes with open mouths at every end: a mouth that would show is closed on the copy by cloning the
# piece's own tissue into it (part, centre u, v, radius as a fraction of the larger side, source u, v; top-left based)
CLOSE = {
    'a3_fragment': [
        ('Pata_Frontal_Cerca_Alta', .18, .20, .16, .55, .48), ('Pata_Frontal_Cerca_Alta', .57, .91, .08, .62, .72),
        ('Pata_Frontal_Lejos_Alta', .20, .20, .16, .58, .50), ('Pata_Frontal_Lejos_Alta', .50, .93, .07, .56, .74),
        ('Pata_Trasera_Cerca_Alta', .20, .20, .16, .60, .50), ('Pata_Trasera_Cerca_Alta', .60, .92, .08, .62, .72),
        ('Pata_Trasera_Lejos_Alta', .20, .18, .16, .60, .50), ('Pata_Trasera_Lejos_Alta', .50, .94, .07, .56, .76),
        ('Pata_Frontal_Cerca_Baja', .20, .17, .14, .32, .52), ('Pata_Frontal_Lejos_Baja', .20, .17, .14, .32, .52),
        ('Pata_Trasera_Cerca_Baja', .18, .17, .14, .30, .52), ('Pata_Trasera_Lejos_Baja', .18, .16, .14, .30, .52),
        ('Torso', .23, .76, .10, .36, .55), ('Torso', .47, .77, .10, .58, .55),
        ('Zarcillo_Caudal', .88, .30, .13, .72, .52)],
    'a3_blade': [
        ('Muslo_Cercano', .85, .08, .10, .70, .32), ('Muslo_Lejano', .75, .05, .10, .60, .30),
        ('Pierna_Cercana', .30, .05, .10, .38, .32),
        ('Pierna_Lejana', .15, .04, .10, .26, .28), ('Pierna_Lejana', .75, .95, .08, .68, .74),
        ('Pie_Cercano', .35, .08, .11, .40, .34), ('Pie_Lejano', .27, .09, .12, .36, .36)],
    'a3_automaton': [
        ('Antebrazo', .25, .90, .10, .42, .68), ('Mano', .70, .07, .10, .60, .30),
        ('Muslo', .40, .07, .10, .50, .35), ('Pierna_Inferior', .50, .93, .10, .50, .70),
        ('Pie', .55, .07, .09, .55, .36),
        # the shoulder pads' arm holes (the arm's top is beneath them)
        ('Hombrera_Izquierda', .72, .55, .13, .45, .33), ('Hombrera_Derecha', .22, .55, .13, .52, .33),
        ('Torso', .91, .42, .11, .70, .40), ('Torso', .09, .46, .11, .30, .42)],
}
# a band of a piece kept (top-left v0..v1), its cut ends feathered over a fraction of its height (the Nexo's stalk tubes)
TRIM = {
    ('a3_nexus', 'Tallo_Inferior'): (.13, .87, .12),
    ('a3_nexus', 'Tallo_Medio'): (.13, .87, .12),
    ('a3_nexus', 'Tallo_Superior'): (.0, .86, .10),
}
# a piece drawn with another piece's art (the Nexo's middle stalk: the straight tube, bent by its joint, not Codex's
# kinked segment whose two mouths and side hole broke every curve)
SRC_OVERRIDE = {('a3_nexus', 'Tallo_Medio'): 'Tallo_Inferior'}
# extra instances of a piece's art: name -> (art, parent, size factor, order)
EXTRA = {
    'a3_automaton': {'Rodilla': ('Codo_Rodilla', 'Pierna_Inferior', .92, 9),
                     'Rodilla_Lejos': ('Codo_Rodilla', 'Pierna_Inferior_Lejos', .92, 9)},
}
PARENT = {
    # the Nexo's hanging sensors hang from the rims of the membranes (Codex hung them from the middle stalk, beside it)
    'a3_nexus': {'Zarcillo_Izquierdo': 'Membrana_Izquierda', 'Zarcillo_Derecho': 'Membrana_Derecha',
                 'Herida_Interrupcion': 'Vesicula_Posterior'},        # the wound opens on the vesicle
    'a3_patroller': {'Mano_Garra_Lejos': 'Antebrazo_Posterior'},     # the far claw belongs to the far forearm
}
REORDER = {
    # lower legs behind their upper legs: the upper leg's end covers the lower one's top
    'a3_fragment': {'Pata_Frontal_Cerca_Alta': 9, 'Pata_Frontal_Cerca_Baja': 8, 'Pata_Frontal_Lejos_Baja': -7,
                    'Pata_Trasera_Cerca_Baja': 5, 'Pata_Trasera_Lejos_Baja': -9},
    'a3_blade': {'Pierna_Cercana': 5, 'Pie_Cercano': 4, 'Pierna_Lejana': -6, 'Pie_Lejano': -7},
    'a3_nexus': {'Tallo_Inferior': -1},
    # a frontal body: both legs stand before the pelvis (its sockets covered)
    'a3_automaton': {'Muslo_Lejos': 6, 'Pierna_Inferior_Lejos': 7, 'Pie_Lejos': 8},
}
# a piece placed so that its point (uv, top-left based) sits on another piece's point; that point is its new pivot.
# Its whole subtree moves with it (in order: attach a parent before its children)
ATTACH = {
    'a3_fragment': {
        'Pata_Frontal_Cerca_Alta': ((.18, .20), 'Torso', (.66, .72)), 'Pata_Frontal_Lejos_Alta': ((.20, .20), 'Torso', (.56, .70)),
        'Pata_Trasera_Cerca_Alta': ((.20, .20), 'Torso', (.24, .74)), 'Pata_Trasera_Lejos_Alta': ((.20, .18), 'Torso', (.36, .72)),
        'Pata_Frontal_Cerca_Baja': ((.20, .17), 'Pata_Frontal_Cerca_Alta', (.57, .84)),
        'Pata_Frontal_Lejos_Baja': ((.20, .17), 'Pata_Frontal_Lejos_Alta', (.50, .86)),
        'Pata_Trasera_Cerca_Baja': ((.18, .17), 'Pata_Trasera_Cerca_Alta', (.60, .84)),
        'Pata_Trasera_Lejos_Baja': ((.18, .16), 'Pata_Trasera_Lejos_Alta', (.50, .86)),
        'Zarcillo_Caudal': ((.88, .30), 'Torso', (.10, .55))},
    'a3_patroller': {
        'Hombro': ((.30, .43), 'Torso', (.86, .72)), 'Brazo_Superior': ((.18, .27), 'Hombro', (.55, .75)),
        'Antebrazo': ((.17, .13), 'Brazo_Superior', (.78, .75)), 'Mano_Garra': ((.10, .27), 'Antebrazo', (.70, .78)),
        'Brazo_Posterior': ((.12, .22), 'Torso', (.10, .28)), 'Antebrazo_Posterior': ((.12, .20), 'Brazo_Posterior', (.82, .78)),
        'Mano_Garra_Lejos': ((.10, .27), 'Antebrazo_Posterior', (.75, .75)),
        'Muslo': ((.22, .35), 'Torso', (.27, .86)), 'Pierna_Inferior': ((.17, .13), 'Muslo', (.42, .90)),
        'Pie': ((.30, .08), 'Pierna_Inferior', (.50, .93)),
        'Muslo_Lejos': ((.22, .35), 'Torso', (.60, .90)), 'Pierna_Inferior_Lejos': ((.17, .13), 'Muslo_Lejos', (.42, .90)),
        'Pie_Lejos': ((.30, .08), 'Pierna_Inferior_Lejos', (.50, .93))},
    'a3_nexus': {
        'Tallo_Inferior': ((.50, .96), 'Base_Anclada', (.42, .62)), 'Tallo_Medio': ((.50, .96), 'Tallo_Inferior', (.50, .40)),
        'Tallo_Superior': ((.50, .96), 'Tallo_Medio', (.50, .40)), 'Vesicula_Posterior': ((.50, .82), 'Tallo_Superior', (.50, .12))},
    # the Autómata keeps Codex's overlapped layout (pivots on the closed tops, below); the knee covers sit on the knees
    'a3_automaton': {
        'Cola_Carnosa': ((.15, .24), 'Pelvis', (.84, .50)),     # Codex left it beside the arm: its root into the hip, behind
        'Rodilla': ((.50, .50), 'Pierna_Inferior', (.45, .10)), 'Rodilla_Lejos': ((.50, .50), 'Pierna_Inferior_Lejos', (.45, .10))},
}


def clone_close(im, cu, cv, r, su, sv):
    """A hollow mouth closed with the piece's own tissue: the disc around (cu, cv) takes the pixels around (su, sv)."""
    a = np.asarray(im).astype(np.float32)
    h, w = a.shape[:2]
    L = max(w, h)
    yy, xx = np.mgrid[0:h, 0:w]
    d = np.sqrt((xx + .5 - cu * w) ** 2 + (yy + .5 - cv * h) ** 2) / L
    k = np.clip((r - d) / max(1e-4, r * .35), 0, 1)
    k = k * k * (3 - 2 * k)
    dx, dy = int(round((su - cu) * w)), int(round((sv - cv) * h))
    sx, sy = np.clip(xx + dx, 0, w - 1), np.clip(yy + dy, 0, h - 1)
    src = a[sy, sx]
    out = a.copy()
    out[..., :3] = a[..., :3] * (1 - k[..., None]) + src[..., :3] * k[..., None]
    out[..., 3] = np.maximum(a[..., 3], src[..., 3] * k)
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), 'RGBA')


def trim(im, v0, v1, feather):
    a = np.asarray(im).astype(np.float32)
    h = a.shape[0]
    a = a[int(round(v0 * h)):int(round(v1 * h))].copy()
    n = a.shape[0]
    f = max(1, int(round(feather * n)))
    ramp = np.ones(n, np.float32)
    ramp[:f] = np.linspace(0, 1, f)
    ramp[-f:] = np.minimum(ramp[-f:], np.linspace(1, 0, f))
    a[..., 3] *= ramp[:, None]
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'RGBA')
# far-side instance names (Codex's DUPLICATES, same PNG)
FAR = '_Lejos'


def build(rig, preview=None):
    folder, height = SPECIES[rig]
    parts = PARTS[folder]
    place = PLACEMENT[folder]
    kinds = KIND.get(rig, {})
    entries = []
    for i, (name, parent, piv, order, _desc) in enumerate(parts):
        if name in EXCLUDE.get(rig, set()):
            continue
        piv = PIVOT.get((rig, name), piv)
        parent = PARENT.get(rig, {}).get(name, parent)
        art = SRC_OVERRIDE.get((rig, name), name)
        im = Image.open(SRC / folder / (art + '.png')).convert('RGBA')
        if (rig, name) in TRIM:
            im = trim(im, *TRIM[(rig, name)])
        for (pn, cu, cv, r, su, sv) in CLOSE.get(rig, []):
            if pn == art:
                im = clone_close(im, cu, cv, r, su, sv)
        if name in FLIP.get(rig, set()):
            im = im.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
            piv = (1 - piv[0], piv[1])
        if name in AUTO_CAPS.get(rig, set()):
            im, _ = act1.fill_caps(im)
        for (pn, cu, cv, r0, r1) in FADES.get(rig, []):
            if pn == name:
                im = act1.fade(im, piv[0] if cu is None else cu, piv[1] if cv is None else cv, r0, r1)
        x, y, w, h = place[i]
        ox, oy = OFFSET.get(rig, {}).get(name, (0, 0))
        entries.append(_entry(name, art, parent, piv, REORDER.get(rig, {}).get(name, order), im, x + ox, y + oy, w, h,
                              kinds.get(name, 'base')))
    # the far-side instances: their own bones on the same art, drawn behind (Codex composes them first)
    byindex = {i: p[0] for i, p in enumerate(parts)}
    dup_names = {byindex[d[0]] for d in DUPLICATES.get(folder, [])}
    byname = {e['name']: e for e in entries}
    for idx, x, y, w, h, _angle in DUPLICATES.get(folder, []):
        name = byindex[idx]
        src = byname[name]
        parent = src['parent'] + FAR if src['parent'] in dup_names else src['parent']
        far = name + FAR
        ox, oy = OFFSET.get(rig, {}).get(far, (0, 0))
        entries.append(_entry(far, name, PARENT.get(rig, {}).get(far, parent), src['piv'],
                              REORDER.get(rig, {}).get(far, src['order'] - 20), src['im'], x + ox, y + oy, w, h, 'base'))
    byname = {e['name']: e for e in entries}
    for name, (art, parent, factor, order) in EXTRA.get(rig, {}).items():
        src = next(e for e in entries if e['src'] == art)
        cx, cy = src['left'] + src['dw'] / 2, src['top'] + src['dh'] / 2
        entries.append(_entry(name, art, parent, src['piv'], order, src['im'], cx, cy, src['dw'] * factor, src['dh'] * factor, 'base'))
    byname = {e['name']: e for e in entries}
    for name, (uv, target, tuv) in ATTACH.get(rig, {}).items():
        e, t = byname[name], byname[target]
        tx, ty = t['left'] + tuv[0] * t['dw'], t['top'] + tuv[1] * t['dh']
        nl, nt = tx - uv[0] * e['dw'], ty - uv[1] * e['dh']
        dx, dy = nl - e['left'], nt - e['top']
        e['left'], e['top'] = nl, nt
        e['piv'] = uv
        e['jx'], e['jy'] = tx, ty
        # its subtree moves with it
        stack = [name]
        while stack:
            p = stack.pop()
            for c in entries:
                if c['parent'] == p:
                    c['left'] += dx; c['top'] += dy; c['jx'] += dx; c['jy'] += dy
                    stack.append(c['name'])
    L = T = 1e9
    R = B = -1e9
    for e in entries:
        if e['kind'] != 'base':
            continue
        bb = act1.alpha_box(e['im'])
        L, T = min(L, e['left'] + bb[0] * e['f']), min(T, e['top'] + bb[1] * e['f'])
        R, B = max(R, e['left'] + bb[2] * e['f']), max(B, e['top'] + bb[3] * e['f'])
    FH, CX = B - T, (L + R) / 2
    if preview is not None:
        preview.append((rig, entries))
    out_dir = OUT / rig
    out_dir.mkdir(parents=True, exist_ok=True)
    scale = DENSITY * height / FH
    out = []
    written = {}
    for e in entries:
        im = e['im']
        bb = im.getbbox()
        crop = im.crop(bb)
        # one texture per piece: an instance of the same art at a slightly different box reuses it (scaled by h)
        if e['src'] not in written:
            tw = max(4, round(crop.width * e['f'] * scale))
            th = max(4, round(crop.height * e['f'] * scale))
            crop.resize((tw, th), Image.Resampling.LANCZOS).save(out_dir / (e['src'] + '.png'), optimize=True)
            written[e['src']] = True
        px = (e['piv'][0] * im.width - bb[0]) / crop.width
        py = 1 - (e['piv'][1] * im.height - bb[1]) / crop.height
        a = np.asarray(im.split()[-1]) > 128
        rows = np.nonzero(a.any(axis=1))[0]
        low = rows.max()
        band = a[max(rows.min(), low - max(2, (low - rows.min()) // 30)):low + 1]
        cols = np.nonzero(band.any(axis=0))[0]
        tipx = e['left'] + cols.mean() * e['f']
        tipy = e['top'] + low * e['f']
        part = dict(id=e['name'], parent='' if e['parent'] in ('Root', 'VFX_Root') else e['parent'], kind=e['kind'],
                    x=round((e['jx'] - CX) / FH, 5), y=round((B - e['jy']) / FH, 5),
                    pivotX=round(px, 4), pivotY=round(py, 4), h=round(crop.height * e['f'] / FH, 5), order=e['order'],
                    tipX=round((tipx - CX) / FH, 5), tipY=round((B - tipy) / FH, 5))
        if e['src'] != e['name']:
            part['src'] = e['src']
        out.append(part)
    root = next(q for q in out if not q['parent'])
    return dict(id=rig, worldHeight=height, figurePx=round(FH, 2), width=round((R - L) / FH, 4), centerX=root['x'], parts=out)


def _entry(name, src, parent, piv, order, im, x, y, w, h, kind):
    f = min(w / im.width, h / im.height)
    dw, dh = im.width * f, im.height * f
    left, top = x - dw / 2, y - dh / 2
    return dict(name=name, src=src, parent=parent, piv=piv, order=order, im=im, f=f, left=left, top=top, dw=dw, dh=dh,
                jx=left + piv[0] * dw, jy=top + piv[1] * dh, kind=kind)


def render(entries, S=2, show=()):
    from PIL import ImageDraw
    canvas = Image.new('RGBA', (960 * S, 640 * S), (40, 34, 40, 255))
    for e in sorted(entries, key=lambda e: e['order']):
        if e['kind'] != 'base' and e['kind'] not in show:
            continue
        q = e['im'].resize((max(1, round(e['dw'] * S)), max(1, round(e['dh'] * S))), Image.Resampling.LANCZOS)
        canvas.alpha_composite(q, (round(e['left'] * S), round(e['top'] * S)))
    d = ImageDraw.Draw(canvas)
    for e in entries:
        jx, jy = e['jx'] * S, e['jy'] * S
        d.ellipse((jx - 5, jy - 5, jx + 5, jy + 5), outline=(0, 255, 255), width=2)
        d.text((jx + 7, jy - 6), e['name'][:20], fill=(255, 255, 0))
    return canvas


if __name__ == '__main__':
    preview = [] if '--preview' in sys.argv else None
    only = [a for a in sys.argv[1:] if a in SPECIES]
    rigs = [build(r, preview) for r in SPECIES]
    (OUT / 'enemy_rigs.json').write_text(json.dumps(dict(source='09_docs/Enemies_Act3_Redesign (Codex)', rigs=rigs), indent=1), encoding='utf-8')
    for r in rigs:
        print(f"{r['id']:13s} figure {r['figurePx']}px width {r['width']}  bones {len(r['parts'])}")
    if preview is not None:
        out = sys.argv[sys.argv.index('--preview') + 1]
        for rig, entries in preview:
            if not only or rig in only:
                render(entries).save(out.replace('.png', f'_{rig}.png'))
