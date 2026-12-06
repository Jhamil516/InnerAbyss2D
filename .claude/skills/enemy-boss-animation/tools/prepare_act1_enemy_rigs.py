"""Prepares the articulated rigs of the five common enemies of the Act I from Codex's pieces.

Source : 09_docs/Enemies_Act1_Redesign/Production_Assets/<Species>/*.png  (never modified)
Output : Assets/_InnerAbyss2D/Resources/Enemies/act1_rig/<rig>/<Part>.png   (+ _n via make_normals.py)
         Assets/_InnerAbyss2D/Resources/Enemies/act1_rig/enemy_rigs.json

Layout = Codex's own review composition (build_package.py, PLACEMENT): every piece is fitted into its box
(min(w/W, h/H)) and centred on (x, y) of a 960 x 640 canvas; its joint is the suggested pivot (top-left based).
Joints are exported in FIGURE units (figure height = 1, x = 0 at the figure's centre, y = 0 at its lowest opaque
pixel), so the runtime only multiplies by the profile's worldHeight. Technical fixes on the copies only:
- the opaque circular "caps" Codex left at the cut ends of some segments fade out around the joint (FADES), so
  the piece over them (or under them) carries the silhouette instead of a flat disc;
- resampled to DENSITY px per world unit at the profile height.
Run with the isolated tools venv:  <venv>/Scripts/python.exe -I prepare_act1_enemy_rigs.py [--preview out.png]
"""
import json
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[4]
SRC = ROOT / '09_docs/Enemies_Act1_Redesign/Production_Assets'
OUT = ROOT / 'Assets/_InnerAbyss2D/Resources/Enemies/act1_rig'
DENSITY = 230.0

SPECIES = {   # rig id: (Codex folder, world height of the v2 profile)
    'fragment': ('Fragmento_Adaptativo', 1.05), 'macrophage': ('Macrofago_Rastreador', 1.45),
    'immune': ('Centinela_Inmunologico', 1.60), 'spore': ('Entidad_de_Esporas', 1.70), 'parasite': ('Parasito_Flotante', 1.25),
}

# ---- copied from build_package.py (PARTS: name, parent, pivot top-left, order; PLACEMENT: x, y, max w, max h)
PARTS = {
    "Fragmento_Adaptativo": [
        ("Torso_Caparazon", "Root", (.45,.64), 0), ("Cabeza", "Torso_Caparazon", (.18,.63), 18),
        ("Mandibula", "Cabeza", (.16,.35), 19), ("Cuello", "Torso_Caparazon", (.18,.52), 12),
        ("Pata_Delantera_Superior", "Torso_Caparazon", (.68,.21), 14), ("Pata_Delantera_Inferior", "Pata_Delantera_Superior", (.55,.08), 15),
        ("Pata_Trasera_Superior", "Torso_Caparazon", (.74,.25), -8), ("Pata_Trasera_Inferior", "Pata_Trasera_Superior", (.25,.13), -7),
        ("Aletas_Dorsales", "Torso_Caparazon", (.52,.76), 8), ("Cola", "Torso_Caparazon", (.89,.50), -10),
        ("Armadura_Variante", "Torso_Caparazon", (.51,.67), 9), ("Aletas_Agile", "Torso_Caparazon", (.52,.76), 9),
    ],
    "Macrofago_Rastreador": [
        ("Torso_Muscular", "Root", (.46,.66), 0), ("Craneo_Mandibula_Superior", "Torso_Muscular", (.18,.57), 18),
        ("Mandibula_Inferior", "Craneo_Mandibula_Superior", (.14,.32), 19), ("Cuello", "Torso_Muscular", (.13,.62), 12),
        ("Pata_Delantera_Superior", "Torso_Muscular", (.69,.22), 14), ("Pata_Delantera_Inferior", "Pata_Delantera_Superior", (.28,.09), 15),
        ("Pata_Trasera_Superior", "Torso_Muscular", (.31,.25), -8), ("Pata_Trasera_Inferior", "Pata_Trasera_Superior", (.25,.10), -7),
        ("Placa_Espalda", "Torso_Muscular", (.51,.78), 8), ("Apendice_Lateral", "Torso_Muscular", (.18,.52), -9),
        ("Membrana_Alerta", "Cuello", (.16,.50), 13), ("Ojo_Nucleo", "Craneo_Mandibula_Superior", (.50,.50), 20),
    ],
    "Centinela_Inmunologico": [
        ("Torso_Peto", "Root", (.50,.67), 0), ("Cabeza", "Torso_Peto", (.35,.82), 18),
        ("Placa_Espalda", "Torso_Peto", (.50,.52), -10), ("Nucleo", "Torso_Peto", (.50,.50), 12),
        ("Brazo_Delantero_Superior", "Torso_Peto", (.48,.12), 14), ("Brazo_Delantero_Antebrazo", "Brazo_Delantero_Superior", (.14,.53), 15),
        ("Brazo_Trasero_Superior", "Torso_Peto", (.48,.13), -8), ("Brazo_Trasero_Antebrazo", "Brazo_Trasero_Superior", (.18,.48), -7),
        ("Pierna_Delantera_Superior", "Torso_Peto", (.51,.09), 4), ("Pierna_Delantera_Inferior", "Pierna_Delantera_Superior", (.48,.08), 5),
        ("Pierna_Trasera_Articulada", "Torso_Peto", (.45,.08), -6), ("Escudo", "Brazo_Delantero_Antebrazo", (.30,.50), 25),
    ],
    "Entidad_de_Esporas": [
        ("Base_Tronco", "Root", (.50,.80), 0), ("Raices_Principales", "Base_Tronco", (.15,.15), -10),
        ("Raices_Secundarias", "Base_Tronco", (.13,.16), -11), ("Tallo_Flexible", "Base_Tronco", (.48,.83), 4),
        ("Corona_Izquierda", "Tallo_Flexible", (.90,.89), 10), ("Corona_Derecha", "Tallo_Flexible", (.10,.90), 11),
        ("Petalo_Frontal", "Tallo_Flexible", (.22,.83), 13), ("Petalo_Posterior", "Tallo_Flexible", (.15,.85), 8),
        ("Bulbo_Cerrado", "Tallo_Flexible", (.15,.55), 15), ("Bulbo_Cargado", "Tallo_Flexible", (.15,.55), 15),
        ("Nucleo_Luminoso", "Bulbo_Cargado", (.50,.50), 16), ("Semilla_Proyectil", "VFX_Root", (.50,.50), 24),
    ],
    "Parasito_Flotante": [
        ("Cuerpo_Central", "Root", (.50,.50), 0), ("Cresta", "Cuerpo_Central", (.50,.78), 12),
        ("Ojo_Nucleo", "Cuerpo_Central", (.50,.50), 20), ("Membrana_Ventral", "Cuerpo_Central", (.50,.25), 13),
        ("Aleta_Superior_Izquierda", "Cuerpo_Central", (.86,.65), -8), ("Aleta_Superior_Derecha", "Cuerpo_Central", (.10,.65), 10),
        ("Aleta_Inferior_Izquierda", "Cuerpo_Central", (.82,.20), -7), ("Aleta_Inferior_Derecha", "Cuerpo_Central", (.15,.20), 9),
        ("Tentaculo_Izquierdo", "Cuerpo_Central", (.72,.10), -5), ("Tentaculo_Derecho", "Cuerpo_Central", (.28,.10), 7),
        ("Puntas_Cola", "Cuerpo_Central", (.88,.15), -9), ("Membrana_Picado", "Cuerpo_Central", (.25,.50), 11),
    ],
}
PLACEMENT = {
    "Fragmento_Adaptativo": [(450,305,300,200),(625,294,195,185),(631,374,150,75),(566,329,135,100),
        (548,420,130,140),(548,482,105,135),(348,416,140,130),(349,489,115,130),
        (420,201,250,140),(251,325,185,95),(450,272,230,140),(420,208,200,108)],
    "Macrofago_Rastreador": [(441,316,330,205),(638,303,218,165),(649,372,174,92),(552,345,130,112),
        (553,426,158,144),(559,501,130,140),(330,439,155,133),(329,505,130,134),
        (447,229,288,125),(256,348,200,86),(576,385,135,92),(680,300,70,55)],
    "Centinela_Inmunologico": [(484,311,240,245),(499,155,140,140),(435,285,195,240),(498,312,80,80),
        (580,337,110,160),(634,419,123,145),(368,332,115,140),(391,408,117,130),
        (544,475,109,151),(544,558,98,140),(420,516,125,200),(714,383,166,325)],
    "Entidad_de_Esporas": [(485,469,260,235),(368,543,290,130),(590,541,260,130),(486,348,132,230),
        (373,217,275,165),(602,216,275,165),(535,270,210,160),(444,257,190,130),
        (496,323,135,125),(496,323,165,145),(514,309,100,98),(748,301,125,90)],
    "Parasito_Flotante": [(500,276,245,235),(510,176,215,125),(553,283,115,111),(511,378,165,105),
        (373,202,220,115),(640,206,215,110),(390,348,225,120),(626,354,225,120),
        (393,480,178,245),(609,481,178,245),(291,422,240,135),(531,409,170,100)],
}

# visibility classes (not part of the idle silhouette): variant layers, swaps and effects
KIND = {
    'fragment': {'Armadura_Variante': 'armored', 'Aletas_Agile': 'agile'},
    'macrophage': {'Membrana_Alerta': 'alert'},
    'spore': {'Bulbo_Cargado': 'charged', 'Nucleo_Luminoso': 'charged', 'Semilla_Proyectil': 'seed'},
    'parasite': {'Membrana_Picado': 'dive'},
}
# joint fixes: (part, centre uv top-left or None = the pivot, inner radius, outer radius) as fractions of the
# piece's longest side: the flat cut disc at a joint fades out under the piece it meets
def _caps(*items):
    # (part, u, v, radius): a disc at (u, v) of the original PNG, radius as a fraction of its longest side
    return [(n, u, v, r, r * 1.45) for (n, u, v, r) in items]


FADES = {
    'fragment': _caps(('Torso_Caparazon', .17, .79, .075), ('Torso_Caparazon', .83, .72, .06), ('Cuello', .17, .78, .105),
                      ('Cuello', .80, .30, .12), ('Mandibula', .24, .25, .075), ('Pata_Delantera_Superior', .88, .15, .1),
                      ('Pata_Trasera_Superior', .86, .18, .09), ('Pata_Delantera_Inferior', .72, .17, .085),
                      ('Pata_Trasera_Inferior', .18, .18, .09)),
    'immune': _caps(('Brazo_Delantero_Superior', .45, .91, .09), ('Brazo_Delantero_Antebrazo', .08, .45, .07),
                    ('Brazo_Trasero_Superior', .47, .93, .08), ('Brazo_Trasero_Antebrazo', .07, .42, .065),
                    ('Pierna_Delantera_Superior', .48, .06, .075), ('Pierna_Delantera_Superior', .40, .93, .07),
                    ('Pierna_Delantera_Inferior', .40, .06, .07), ('Pierna_Trasera_Articulada', .30, .06, .07),
                    ('Cabeza', .35, .90, .09)),
    'spore': _caps(('Base_Tronco', .53, .10, .085), ('Tallo_Flexible', .90, .10, .075), ('Tallo_Flexible', .32, .90, .11),
                   ('Corona_Izquierda', .93, .85, .065), ('Corona_Derecha', .06, .88, .065), ('Petalo_Frontal', .10, .90, .065),
                   ('Petalo_Posterior', .10, .90, .065), ('Bulbo_Cerrado', .05, .55, .075), ('Bulbo_Cargado', .05, .55, .07),
                   ('Raices_Principales', .15, .13, .075), ('Raices_Secundarias', .10, .13, .06)),
}
# the automatic cap detection (flat pink discs) is reliable only where it was checked part by part
AUTO_CAPS = {'macrophage'}
# joint fixes by re-parenting / re-ordering (the rig's own tree, when Codex's pivot is not on its parent)
REPARENT = {}
FLIP = {'macrophage': {'Apendice_Lateral'}}
# small placement corrections in composition px (dx, dy): pieces that float off what holds them
OFFSET = {
    'immune': {'Escudo': (-26, 12)},                                     # its back over the hand: held, not floating
    'parasite': {'Tentaculo_Izquierdo': (18, -52), 'Tentaculo_Derecho': (-14, -52)},   # rooted under the body
    'spore': {'Tallo_Flexible': (0, 18)},
}
REORDER = {'spore': {'Tallo_Flexible': -1}}   # the stem grows out from behind the base (no seam at its foot)


def box_mean(x, r):
    k = 2*r+1
    p = np.pad(x, r, mode='edge')
    c = p.cumsum(0).cumsum(1)
    c = np.pad(c, ((1,0),(1,0)))
    s = c[k:,k:] - c[:-k,k:] - c[k:,:-k] + c[:-k,:-k]
    return s / (k*k)

def cap_mask(a, std_max=8.5, min_area=120):
    rgb = a[..., :3].astype(np.float32); al = a[..., 3]
    lum = rgb @ np.array([.299,.587,.114], np.float32)
    m = box_mean(lum, 3); v = box_mean(lum*lum, 3) - m*m
    std = np.sqrt(np.maximum(v, 0))
    r, g, b = rgb[...,0], rgb[...,1], rgb[...,2]
    pinkish = (r > 120) & (r < 248) & (g > 70) & (g < 195) & (b > 75) & (b < 200) & (r - g > 30) & (abs(b - g) < 40)
    flat = (std < std_max) & (al > 200) & pinkish
    # connected components (4-neighbour flood) by scipy-free labelling
    h, w = flat.shape
    lab = np.zeros((h, w), np.int32); n = 0; comps = []
    for y0 in range(h):
        row = flat[y0]
        for x0 in np.nonzero(row & (lab[y0] == 0))[0]:
            if lab[y0, x0]: continue
            n += 1; stack = [(y0, x0)]; lab[y0, x0] = n; pix = []
            while stack:
                y, x = stack.pop(); pix.append((y, x))
                for dy, dx in ((1,0),(-1,0),(0,1),(0,-1)):
                    yy, xx = y+dy, x+dx
                    if 0 <= yy < h and 0 <= xx < w and flat[yy, xx] and not lab[yy, xx]:
                        lab[yy, xx] = n; stack.append((yy, xx))
            if len(pix) >= min_area:
                ys = np.array([p[0] for p in pix]); xs = np.array([p[1] for p in pix])
                bw, bh = int(np.ptp(xs))+1, int(np.ptp(ys))+1
                fill = len(pix) / (bw*bh)
                if fill > .55 and min(bw, bh) > 8: comps.append(n)
    return np.isin(lab, comps)


def dilate(m, r):
    out = m.copy()
    for dy in range(-r, r + 1):
        for dx in range(-r, r + 1):
            if dx * dx + dy * dy <= r * r:
                out |= np.roll(np.roll(m, dy, 0), dx, 1)
    return out


def fill_caps(im):
    """The flat cut discs Codex's cut-outs keep at segment ends (and their rim) become transparent with a soft edge:
    at a joint the neighbouring piece carries the silhouette, so a bend never shows a pink plate."""
    a = np.asarray(im).copy()
    m = cap_mask(a)
    if not m.any():
        return im, 0
    m = dilate(m, 7)
    soft = box_mean(m.astype(np.float32), 3)
    a[..., 3] = (a[..., 3].astype(np.float32) * (1 - np.clip(soft * 1.4, 0, 1))).astype(np.uint8)
    return Image.fromarray(a, 'RGBA'), int(m.sum())


def alpha_box(im, level=40):
    return im.split()[3].point(lambda v: 255 if v > level else 0).getbbox()


def fade(im, cu, cv, r0, r1):
    a = np.asarray(im).astype(np.float32)
    h, w = a.shape[:2]
    L = max(w, h)
    yy, xx = np.mgrid[0:h, 0:w]
    d = np.sqrt((xx + .5 - cu * w) ** 2 + (yy + .5 - cv * h) ** 2) / L
    k = np.clip((d - r0) / max(1e-4, r1 - r0), 0, 1)
    k = k * k * (3 - 2 * k)
    a[..., 3] *= k
    return Image.fromarray(a.astype(np.uint8), 'RGBA')


def build(rig, preview=None):
    folder, height = SPECIES[rig]
    parts = PARTS[folder]
    place = PLACEMENT[folder]
    kinds = KIND.get(rig, {})
    entries = []
    for i, (name, parent, piv, order) in enumerate(parts):
        im = Image.open(SRC / folder / (name + '.png')).convert('RGBA')
        if name in FLIP.get(rig, set()):
            im = im.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
            piv = (1 - piv[0], piv[1])
        if rig in AUTO_CAPS:
            im, _ = fill_caps(im)
        for (pn, cu, cv, r0, r1) in FADES.get(rig, []):
            if pn == name:
                im = fade(im, piv[0] if cu is None else cu, piv[1] if cv is None else cv, r0, r1)
        x, y, w, h = place[i]
        ox, oy = OFFSET.get(rig, {}).get(name, (0, 0))
        x, y = x + ox, y + oy
        f = min(w / im.width, h / im.height)
        dw, dh = im.width * f, im.height * f
        left, top = x - dw / 2, y - dh / 2
        entries.append(dict(name=name, parent=REPARENT.get(rig, {}).get(name, parent), piv=piv,
                            order=REORDER.get(rig, {}).get(name, order), im=im, f=f, left=left, top=top, dw=dw, dh=dh,
                            jx=left + piv[0] * dw, jy=top + piv[1] * dh, kind=kinds.get(name, 'base')))
    # the figure: the base pieces of the idle pose
    L = T = 1e9
    R = B = -1e9
    for e in entries:
        if e['kind'] != 'base':
            continue
        bb = alpha_box(e['im'])
        L, T = min(L, e['left'] + bb[0] * e['f']), min(T, e['top'] + bb[1] * e['f'])
        R, B = max(R, e['left'] + bb[2] * e['f']), max(B, e['top'] + bb[3] * e['f'])
    FH, CX = B - T, (L + R) / 2
    if preview is not None:
        canvas = Image.new('RGBA', (960, 640), (40, 34, 40, 255))
        for e in sorted(entries, key=lambda e: e['order']):
            if e['kind'] != 'base':
                continue
            q = e['im'].resize((max(1, round(e['dw'])), max(1, round(e['dh']))), Image.Resampling.LANCZOS)
            canvas.alpha_composite(q, (round(e['left']), round(e['top'])))
        preview.append((rig, canvas))
    out_dir = OUT / rig
    out_dir.mkdir(parents=True, exist_ok=True)
    scale = DENSITY * height / FH
    out = []
    for e in entries:
        im = e['im']
        bb = im.getbbox()
        crop = im.crop(bb)
        tw = max(4, round(crop.width * e['f'] * scale))
        th = max(4, round(crop.height * e['f'] * scale))
        crop.resize((tw, th), Image.Resampling.LANCZOS).save(out_dir / (e['name'] + '.png'), optimize=True)
        px = (e['piv'][0] * im.width - bb[0]) / crop.width
        py = 1 - (e['piv'][1] * im.height - bb[1]) / crop.height
        out.append(dict(id=e['name'], parent='' if e['parent'] in ('Root', 'VFX_Root') else e['parent'], kind=e['kind'],
                        x=round((e['jx'] - CX) / FH, 5), y=round((B - e['jy']) / FH, 5),
                        pivotX=round(px, 4), pivotY=round(py, 4), h=round(crop.height * e['f'] / FH, 5), order=e['order']))
    return dict(id=rig, worldHeight=height, figurePx=round(FH, 2), width=round((R - L) / FH, 4), parts=out)


if __name__ == '__main__':
    preview = [] if '--preview' in sys.argv else None
    rigs = [build(r, preview) for r in SPECIES]
    (OUT / 'enemy_rigs.json').write_text(json.dumps(dict(source='09_docs/Enemies_Act1_Redesign (Codex)', rigs=rigs), indent=1), encoding='utf-8')
    for r in rigs:
        print(f"{r['id']:10s} figure {r['figurePx']}px width {r['width']}  pieces {len(r['parts'])}")
    if preview is not None:
        out = sys.argv[sys.argv.index('--preview') + 1]
        sheet = Image.new('RGBA', (960 * 3, 640 * 2), (20, 20, 20, 255))
        for i, (rig, c) in enumerate(preview):
            sheet.alpha_composite(c, ((i % 3) * 960, (i // 3) * 640))
        sheet.save(out)
