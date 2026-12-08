"""Prepares the articulated rigs of the five common enemies of the Act IV (Santuario del Pulso).

Source : 09_docs/Enemies_Act4_Redesign/Production_Assets/<Species>/*.png  (never modified)
         09_docs/Enemies_Act4_Redesign/build_package.py  (Codex's SPECS table, read with ast; the far-side instances of
         its compose(): mirrored, darker, behind)
Output : Assets/_InnerAbyss2D/Resources/Enemies/act4_rig/<rig>/<Part>.png   (+ _n via make_normals.py)
         Assets/_InnerAbyss2D/Resources/Enemies/act4_rig/enemy_rigs.json

Same layout rule as the Acts I–III scripts: Codex's review composition (piece fitted into its box and centred; joint =
its pivot, top-left based), joints exported in figure units. A far-side instance is its own bone on the same texture
("src"), drawn mirrored ("flip") and darker ("shade") as Codex composed it: no duplicated PNG. Technical fixes on the
copies only; originals untouched.
Run with the isolated tools venv:  <venv>/Scripts/python.exe -I prepare_act4_enemy_rigs.py [--preview out.png]
"""
import ast
import importlib.util
import json
import sys
from pathlib import Path

from PIL import Image
import numpy as np

HERE = Path(__file__).resolve().parent


def _load(name, file):
    spec = importlib.util.spec_from_file_location(name, HERE / file)
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


act1 = _load('act1', 'prepare_act1_enemy_rigs.py')
act3 = _load('act3', 'prepare_act3_enemy_rigs.py')

ROOT = Path(__file__).resolve().parents[4]
PKG = ROOT / '09_docs/Enemies_Act4_Redesign'
SRC = PKG / 'Production_Assets'
OUT = ROOT / 'Assets/_InnerAbyss2D/Resources/Enemies/act4_rig'
DENSITY = 230.0

SPECIES = {   # rig id: (Codex folder, world height of the current profile)
    'a4_echo': ('Eco_Inmunologico', 2.0), 'a4_crawler': ('Rastreador_del_Santuario', 1.25),
    'a4_defender': ('Defensor_del_Santuario', 2.4), 'a4_drifter': ('Errante_del_Santuario', 1.7),
    'a4_sprout': ('Brote_Infeccioso', 1.7),
}


def _codex_specs():
    tree = ast.parse((PKG / 'build_package.py').read_text(encoding='utf-8'))
    for node in tree.body:
        if isinstance(node, ast.Assign) and len(node.targets) == 1 and isinstance(node.targets[0], ast.Name) and node.targets[0].id == 'SPECS':
            return ast.literal_eval(node.value)
    raise KeyError('SPECS')


SPECS = _codex_specs()

# Codex's compose(): far-side instances (part, dx, dy), their size factor, shade, how far behind, and whether they are
# mirrored. Codex mirrored every far limb; the Eco's and the Defensor's are kept unmirrored here (a mirrored far foot or
# claw pointed backwards, against the walk), the Rastreador's splayed legs and the Errante's tentacles stay mirrored
FAR_SETS = {
    'a4_echo': ([('Brazo_Alto', -100, 13), ('Antebrazo', -118, 16), ('Mano_Garra', -132, 11),
                 ('Muslo', 155, -4), ('Pierna_Inferior', 153, -5), ('Pie', 155, 0)], .92, .75, 11, False),
    'a4_crawler': ([('Pata_Frontal_Baja', -61, 3), ('Garra_Frontal', -65, 2),
                    ('Pata_Trasera_Alta', 78, 0), ('Pata_Trasera_Baja', 76, 0), ('Garra_Trasera', 79, 0)], .86, .75, 11, True),
    'a4_defender': ([('Muslo', -75, 0), ('Pierna_Inferior', -74, 2), ('Pie_Ramificado', -78, 0)], .88, .72, 11, False),
    'a4_drifter': ([('Tentaculo_A_Proximal', 34, -4), ('Tentaculo_A_Medio', 43, -5), ('Tentaculo_A_Punta', 49, -6),
                    ('Tentaculo_B_Proximal', -37, 0), ('Tentaculo_B_Medio', -43, 0), ('Tentaculo_B_Punta', -48, 0)], .78, .73, 10, True),
    'a4_sprout': ([], 1, 1, 0, False),
}
FAR = '_Lejos'

EXCLUDE = {}
KIND = {}
# joints moved onto the drawn articulation (top-left based) when Codex's layout is kept
PIVOT = {
    # the Eco keeps Codex's overlapped layout (chained end to end its legs and arm came out far too long): its joints
    # sit on the drawn articulations instead (the thigh's hip ball, the shin's and the foot's top mouths, the shoulder
    # ball, the elbow mouth, the wrist mouth, the shield's hinge bracket)
    ('a4_echo', 'Muslo'): (.8, .14), ('a4_echo', 'Pierna_Inferior'): (.55, .1), ('a4_echo', 'Pie'): (.45, .1),
    ('a4_echo', 'Brazo_Alto'): (.76, .15), ('a4_echo', 'Antebrazo'): (.3, .1), ('a4_echo', 'Mano_Garra'): (.15, .17),
    ('a4_echo', 'Escudo_Cian'): (.1, .48), ('a4_crawler', 'Mandibula_Inferior'): (.14, .38),
    ('a4_sprout', 'Tallo_Inferior'): (.45, .95), ('a4_sprout', 'Tallo_Superior'): (.22, .9), ('a4_sprout', 'Bulbo'): (.5, .92),
}
FLIP = {}
CLOSE = {}
PARENT = {
    # the far front leg's lower segment hangs from the far front upper leg (Codex has no separate upper for it)
    'a4_crawler': {'Pata_Frontal_Baja_Lejos': 'Pata_Frontal_Lejana_Alta'},
}
REORDER = {}
# Codex's review layout left many limb segments floating apart (open tubes beside each other). Every limb is chained
# here: a piece's point (uv on its shown art, top-left based) is set on its parent's point; that point is its joint
ATTACH = {
    'a4_defender': {
        'Pelvis': ((.5, .15), 'Torso', (.25, .88)),
        'Muslo': ((.15, .12), 'Pelvis', (.85, .25)), 'Pierna_Inferior': ((.1, .08), 'Muslo', (.55, .93)),
        'Pie_Ramificado': ((.25, .08), 'Pierna_Inferior', (.7, .93)),
        'Muslo_Lejos': ((.15, .12), 'Pelvis', (.38, .15)), 'Pierna_Inferior_Lejos': ((.1, .08), 'Muslo_Lejos', (.55, .93)),
        'Pie_Ramificado_Lejos': ((.25, .08), 'Pierna_Inferior_Lejos', (.7, .93)),
        'Brazo_Superior': ((.88, .14), 'Torso', (.72, .38)), 'Antebrazo_Ramificado': ((.1, .12), 'Brazo_Superior', (.1, .88)),
        'Cubierta_Articulacion': ((.5, .5), 'Brazo_Superior', (.1, .88)), 'Garra': ((.1, .15), 'Antebrazo_Ramificado', (.62, .55)),
        'Brazo_Lejano': ((.88, .14), 'Torso', (.45, .38)), 'Rama_Secundaria': ((.92, .1), 'Brazo_Lejano', (.12, .9)),
        'Apendice': ((.85, .05), 'Torso', (.2, .4)),
    },
    'a4_crawler': {
        'Pata_Frontal_Alta': ((.85, .3), 'Torso', (.62, .82)), 'Pata_Frontal_Baja': ((.82, .28), 'Pata_Frontal_Alta', (.12, .78)),
        'Garra_Frontal': ((.82, .22), 'Pata_Frontal_Baja', (.1, .85)),
        'Pata_Frontal_Lejana_Alta': ((.85, .3), 'Torso', (.72, .78)),
        'Pata_Frontal_Baja_Lejos': ((.18, .28), 'Pata_Frontal_Lejana_Alta', (.12, .85)),
        'Garra_Frontal_Lejos': ((.18, .22), 'Pata_Frontal_Baja_Lejos', (.9, .85)),
        'Pata_Trasera_Alta': ((.85, .35), 'Torso', (.25, .82)), 'Pata_Trasera_Baja': ((.85, .25), 'Pata_Trasera_Alta', (.12, .82)),
        'Garra_Trasera': ((.75, .15), 'Pata_Trasera_Baja', (.08, .85)),
        'Pata_Trasera_Alta_Lejos': ((.15, .35), 'Torso', (.38, .8)),
        'Pata_Trasera_Baja_Lejos': ((.15, .25), 'Pata_Trasera_Alta_Lejos', (.88, .82)),
        'Garra_Trasera_Lejos': ((.25, .15), 'Pata_Trasera_Baja_Lejos', (.92, .85)),
        'Apendice_Caudal': ((.92, .4), 'Torso', (.06, .5)),
    },
    'a4_drifter': {
        'Tentaculo_A_Proximal': ((.12, .2), 'Cuerpo_Central', (.35, .85)),
        'Tentaculo_A_Medio': ((.08, .15), 'Tentaculo_A_Proximal', (.92, .65)),
        'Tentaculo_A_Punta': ((.05, .78), 'Tentaculo_A_Medio', (.95, .6)),
        'Tentaculo_B_Proximal': ((.08, .2), 'Cuerpo_Central', (.6, .86)),
        'Tentaculo_B_Medio': ((.05, .15), 'Tentaculo_B_Proximal', (.95, .9)),
        'Tentaculo_B_Punta': ((.05, .85), 'Tentaculo_B_Medio', (.95, .85)),
        'Tentaculo_A_Proximal_Lejos': ((.88, .2), 'Cuerpo_Central', (.45, .84)),
        'Tentaculo_A_Medio_Lejos': ((.92, .15), 'Tentaculo_A_Proximal_Lejos', (.08, .65)),
        'Tentaculo_A_Punta_Lejos': ((.95, .78), 'Tentaculo_A_Medio_Lejos', (.05, .6)),
        'Tentaculo_B_Proximal_Lejos': ((.92, .2), 'Cuerpo_Central', (.68, .84)),
        'Tentaculo_B_Medio_Lejos': ((.95, .15), 'Tentaculo_B_Proximal_Lejos', (.05, .9)),
        'Tentaculo_B_Punta_Lejos': ((.95, .85), 'Tentaculo_B_Medio_Lejos', (.05, .85)),
    },
}
OFFSET = {}


def _open_mouth(im):
    """The Brote's firing opening (a localized variant of Codex's charge sac): its front lobe opened into a dark pore with
    a glowing cyan lip. Codex: the crown read as a sensory organ, not as the mouth the spore leaves by."""
    a = np.asarray(im).astype(np.float32)
    h, w = a.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w]
    # an upright, slightly irregular pore (not a round eye): deep crimson inside, fading into the sac's own tissue, a
    # thin moist cyan lip around it
    cu, cv, rx, ry = .80, .44, .11 * w, .2 * h
    wob = 1 + .12 * np.sin(np.arctan2(yy - cv * h, xx - cu * w) * 3 + .6)
    d = np.sqrt(((xx - cu * w) / rx) ** 2 + ((yy - cv * h) / ry) ** 2) / wob
    inside = np.clip((1.0 - d) / .5, 0, 1) ** 1.3
    rim = np.exp(-((d - .95) / .12) ** 2)
    out = a.copy()
    hole = np.array([92, 18, 44], np.float32)
    out[..., :3] = out[..., :3] * (1 - inside[..., None] * .85) + hole * inside[..., None] * .85
    lip = np.array([170, 250, 232], np.float32)
    k = (rim * .55 * (a[..., 3] > 30))[..., None]
    out[..., :3] = out[..., :3] * (1 - k) + lip * k
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), 'RGBA')


# localized variants of a piece (Codex's PNG untouched): name -> (source piece, painter, kind); same joint and box,
# drawn one order above, cross-faded in by the rig
VARIANTS = {
    'a4_sprout': {'Saco_Carga_Abierto': ('Saco_Carga', _open_mouth, 'open')},
}


def _entry(name, src, parent, piv, order, im, x, y, w, h, kind, flip=False, shade=1.0):
    shown = im.transpose(Image.Transpose.FLIP_LEFT_RIGHT) if flip else im
    f = min(w / im.width, h / im.height)
    dw, dh = im.width * f, im.height * f
    left, top = x - dw / 2, y - dh / 2
    sp = (1 - piv[0], piv[1]) if flip else piv        # the pivot on the shown (mirrored) art
    return dict(name=name, src=src, parent=parent, piv=piv, spiv=sp, order=order, im=im, shown=shown, f=f, left=left, top=top,
                dw=dw, dh=dh, jx=left + sp[0] * dw, jy=top + sp[1] * dh, kind=kind, flip=flip, shade=shade)


def build(rig, preview=None):
    folder, height = SPECIES[rig]
    specs = SPECS[folder]
    kinds = KIND.get(rig, {})
    entries = []
    for (name, parent, piv, order, cx, cy, bw, bh) in specs:
        if name in EXCLUDE.get(rig, set()):
            continue
        piv = PIVOT.get((rig, name), piv)
        parent = PARENT.get(rig, {}).get(name, parent)
        im = Image.open(SRC / folder / (name + '.png')).convert('RGBA')
        for (pn, cu, cv, r, su, sv) in CLOSE.get(rig, []):
            if pn == name:
                im = act3.clone_close(im, cu, cv, r, su, sv)
        if name in FLIP.get(rig, set()):
            im = im.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
            piv = (1 - piv[0], piv[1])
        ox, oy = OFFSET.get(rig, {}).get(name, (0, 0))
        entries.append(_entry(name, name, parent, piv, REORDER.get(rig, {}).get(name, order), im, cx + ox, cy + oy, bw, bh,
                              kinds.get(name, 'base')))
    byname = {e['name']: e for e in entries}
    far_parts, factor, shade, behind, mirror = FAR_SETS[rig]
    far_names = {p for p, _, _ in far_parts}
    spec_of = {s[0]: s for s in specs}
    for name, dx, dy in far_parts:
        src = byname[name]
        s = spec_of[name]
        parent = src['parent'] + FAR if src['parent'] in far_names else src['parent']
        far = name + FAR
        ox, oy = OFFSET.get(rig, {}).get(far, (0, 0))
        entries.append(_entry(far, name, PARENT.get(rig, {}).get(far, parent), src['piv'],
                              REORDER.get(rig, {}).get(far, src['order'] - behind), src['im'], s[4] + dx + ox, s[5] + dy + oy,
                              s[6] * factor, s[7] * factor, 'base', flip=mirror, shade=shade))
    for vname, (base, painter, vkind) in VARIANTS.get(rig, {}).items():
        b = next(e for e in entries if e['name'] == base)
        v = dict(b)
        v.update(name=vname, src=vname, im=painter(b['im']), kind=vkind, order=b['order'] + 1)
        v['shown'] = v['im'].transpose(Image.Transpose.FLIP_LEFT_RIGHT) if v['flip'] else v['im']
        entries.append(v)
    byname = {e['name']: e for e in entries}
    for name, (uv, target, tuv) in ATTACH.get(rig, {}).items():
        e, t = byname[name], byname[target]
        tx, ty = t['left'] + tuv[0] * t['dw'], t['top'] + tuv[1] * t['dh']
        nl, nt = tx - uv[0] * e['dw'], ty - uv[1] * e['dh']
        dx, dy = nl - e['left'], nt - e['top']
        e['left'], e['top'] = nl, nt
        # uv is on the shown art; the texture's pivot is mirrored back for a flipped instance
        e['spiv'] = uv
        e['piv'] = (1 - uv[0], uv[1]) if e['flip'] else uv
        e['jx'], e['jy'] = tx, ty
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
        bb = act1.alpha_box(e['shown'])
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
        if e['src'] not in written:
            tw = max(4, round(crop.width * e['f'] * scale))
            th = max(4, round(crop.height * e['f'] * scale))
            crop.resize((tw, th), Image.Resampling.LANCZOS).save(out_dir / (e['src'] + '.png'), optimize=True)
            written[e['src']] = True
        px = (e['piv'][0] * im.width - bb[0]) / crop.width
        py = 1 - (e['piv'][1] * im.height - bb[1]) / crop.height
        a = np.asarray(e['shown'].split()[-1]) > 128
        rows = np.nonzero(a.any(axis=1))[0]
        low = rows.max()
        band = a[max(rows.min(), low - max(2, (low - rows.min()) // 30)):low + 1]
        cols = np.nonzero(band.any(axis=0))[0]
        tipx = e['left'] + cols.mean() * e['f']
        tipy = e['top'] + low * e['f']
        part = dict(id=e['name'], parent='' if e['parent'] in ('Root',) else e['parent'], kind=e['kind'],
                    x=round((e['jx'] - CX) / FH, 5), y=round((B - e['jy']) / FH, 5),
                    pivotX=round(px, 4), pivotY=round(py, 4), h=round(crop.height * e['f'] / FH, 5), order=e['order'],
                    tipX=round((tipx - CX) / FH, 5), tipY=round((B - tipy) / FH, 5))
        if e['src'] != e['name']:
            part['src'] = e['src']
        if e['flip']:
            part['flip'] = True
        if e['shade'] != 1.0:
            part['shade'] = e['shade']
        out.append(part)
    root = next(q for q in out if not q['parent'])
    return dict(id=rig, worldHeight=height, figurePx=round(FH, 2), width=round((R - L) / FH, 4), centerX=root['x'], parts=out)


def render(entries, S=2, show=(), labels=True):
    from PIL import ImageDraw, ImageEnhance
    canvas = Image.new('RGBA', (960 * S, 640 * S), (40, 34, 40, 255))
    for e in sorted(entries, key=lambda e: e['order']):
        if e['kind'] != 'base' and e['kind'] not in show:
            continue
        q = e['shown'].resize((max(1, round(e['dw'] * S)), max(1, round(e['dh'] * S))), Image.Resampling.LANCZOS)
        if e['shade'] != 1.0:
            a = q.split()[-1]
            q = ImageEnhance.Brightness(q).enhance(e['shade']); q.putalpha(a)
        canvas.alpha_composite(q, (round(e['left'] * S), round(e['top'] * S)))
    if labels:
        d = ImageDraw.Draw(canvas)
        for e in entries:
            jx, jy = e['jx'] * S, e['jy'] * S
            d.ellipse((jx - 5, jy - 5, jx + 5, jy + 5), outline=(0, 255, 255), width=2)
            d.text((jx + 7, jy - 6), e['name'][:22], fill=(255, 255, 0))
    return canvas


if __name__ == '__main__':
    preview = [] if '--preview' in sys.argv else None
    only = [a for a in sys.argv[1:] if a in SPECIES]
    rigs = [build(r, preview) for r in SPECIES]
    (OUT / 'enemy_rigs.json').write_text(json.dumps(dict(source='09_docs/Enemies_Act4_Redesign (Codex)', rigs=rigs), indent=1), encoding='utf-8')
    for r in rigs:
        print(f"{r['id']:13s} figure {r['figurePx']}px width {r['width']}  bones {len(r['parts'])}")
    if preview is not None:
        out = sys.argv[sys.argv.index('--preview') + 1]
        for rig, entries in preview:
            if not only or rig in only:
                render(entries).save(out.replace('.png', f'_{rig}.png'))
                render(entries, labels=False).save(out.replace('.png', f'_{rig}_clean.png'))
