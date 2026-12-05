"""Prepares the articulated NPC library (village + Ciudad de Carne) from Codex's NPC_Redesign package.

Source : 09_docs/NPC_Redesign/  (Asset_Data.json + the PNG cutouts and portraits; never modified)
Output : Assets/_InnerAbyss2D/Resources/Npcs/Rig/<Rig>/*.png        resampled copies of the pieces
         Assets/_InnerAbyss2D/Resources/Npcs/Rig/npc_rigs.json       one shared rig definition file
         Assets/_InnerAbyss2D/Resources/Npcs/<Name>/expressions/*.png  village portraits by mood
         Assets/_InnerAbyss2D/Resources/Npcs/Rig/City/portraits/*.png  the nine city role portraits

Layout = Codex's own composition (Animation_References/build_package.py, draw()): a piece's PNG has an 8 px
transparent margin and is pasted at reference_box_px - 8; its joint is pivot_local_px (top-left based, inside
the PNG). The citizen and healer anatomies are drawn with dy = 160 / 125 in the role compositions; their accessories
are already placed in that shifted space. Every joint is exported in FIGURE units: the figure (all base pieces of
the idle pose, antennae included) is 1.0 high, x = 0 at its centre and y = 0 at its lowest opaque pixel (the feet,
or the hem / tendril tips of floating people), so the runtime only multiplies by the NPC's world height.
Only the pieces Codex composes are used for the base pose (Daren's and Sira's heads already carry their antennae).
Run with the isolated tools venv:  <venv>/Scripts/python.exe -I prepare_npc_rigs.py
"""
import json
import math
import shutil
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[4]
SRC = ROOT / '09_docs/NPC_Redesign'
RES = ROOT / 'Assets/_InnerAbyss2D/Resources/Npcs'
OUT = RES / 'Rig'
DENSITY = 320.0   # texture px per world unit at the tallest height the rig is drawn at

data = json.load(open(SRC / 'Asset_Data.json', encoding='utf-8'))['parts']
data = list(data.values()) if isinstance(data, dict) else data
by_file = {d['file']: d for d in data}

# rig id -> (source folder prefix, dy, reference world height, base draw order, extra pieces)
# base pieces are listed back to front exactly as build_package.py composes them
RIGS = {
    'Luma': dict(dy=0, height=1.0, base=['Mantle', 'Leg_L', 'Leg_R', 'Torso', 'Arm_L', 'Arm_R', 'Front_Petal', 'Head', 'Antenna_L', 'Antenna_R'],
                 dir='Village/Luma/Parts'),
    'Daren': dict(dy=0, height=1.65, base=['Cape', 'Leg_L_Upper', 'Leg_R_Upper', 'Leg_L_Foot', 'Leg_R_Foot', 'Torso', 'Neck', 'Arm_L_Upper',
                                           'Arm_R_Upper', 'Arm_L_Hand', 'Arm_R_Hand', 'Shoulder_L', 'Shoulder_R', 'Head'], dir='Village/Daren/Parts'),
    'Sira': dict(dy=0, height=1.6, base=['Veil_L', 'Veil_Mid', 'Veil_R', 'Torso', 'Arm_L', 'Arm_R', 'Hand_L', 'Hand_R', 'Neck_Petal', 'Shoulder_L',
                                         'Shoulder_R', 'Head'], dir='Village/Sira/Parts'),
    'Orven': dict(dy=0, height=1.5, base=['Cloak_L', 'Cloak_MidL', 'Cloak_MidR', 'Cloak_R', 'Foot_L', 'Foot_R', 'Torso', 'Arm_L', 'Arm_R',
                                          'Belt_Scrolls', 'Head_Beard', 'Antenna_L', 'Antenna_R'], dir='Village/Orven/Parts'),
    'Citizen': dict(dy=160, height=1.15, base=['Fin_L', 'Fin_R', 'Arm_L', 'Arm_R', 'Face_Neutral', 'Antenna_L', 'Antenna_R'],
                    dir='City/Citizens/Shared_Parts'),
    'Healer': dict(dy=125, height=1.6, base=['Tendril_1', 'Tendril_2', 'Tendril_3', 'Tendril_4', 'Hand_Tendril_L', 'Hand_Tendril_R', 'Bell', 'Core',
                                            'Frill', 'Eyes'], dir='City/Healer/Shared_Parts'),
    'Guard': dict(dy=0, height=1.95, base=['Back_Plates', 'Leg_L_Upper', 'Leg_R_Upper', 'Leg_L_Foot', 'Leg_R_Foot', 'Torso', 'Arm_L_Upper',
                                           'Arm_R_Upper', 'Arm_L_Claw', 'Arm_R_Claw', 'Shoulder_L', 'Shoulder_R', 'Head_Dome', 'Face_Plate'],
                  dir='City/Guards/Shared_Parts'),
}
# variants swap a base piece on the same joint (same box, the base piece's pivot); props/accessories hang from a bone
VARIANTS = {
    'Luma': {'Village/Luma/Illness/Head_Ill.png': 'Head', 'Village/Luma/Illness/Torso_Ill.png': 'Torso',
             'Village/Luma/Illness/Antenna_L_Droop.png': 'Antenna_L', 'Village/Luma/Illness/Antenna_R_Droop.png': 'Antenna_R',
             'Village/Luma/Illness/Mantle_Wilted.png': 'Mantle'},
    'Citizen': {'City/Citizens/Shared_Parts/Face_Alert.png': 'Face_Neutral', 'City/Citizens/Shared_Parts/Face_Ill.png': 'Face_Neutral'},
}
EXTRAS = {   # file -> (bone, accessory slot dy) ; accessory boxes are already in the shifted space (dy 0)
    'Luma': {'Village/Luma/Props/Lumen_Flower.png': 'Arm_R'},
    'Citizen': {f: 'Face_Neutral' for f in [
        'City/Porters/Accessories/Porter_Harness.png', 'City/Merchant/Accessories/Merchant_Satchel.png',
        'City/Family/Accessories/Family_Wrap.png', 'City/Family/Accessories/Child_Bonnet.png',
        'City/Patients/Accessories/Patient_Patch.png', 'City/Patients/Accessories/Exhausted_Veil.png',
        'City/Refugees/Accessories/Refugee_Shawl.png', 'City/Citizens/Accessories/Weaver_Coil.png',
        'City/Citizens/Accessories/Citizen_Scarf.png']},
    'Healer': {'City/Healer/Accessories/Healer_Tending.png': 'Bell', 'City/Healer/Accessories/Healer_Hood.png': 'Bell',
               'City/Caregivers/Accessories/Caregiver_Shelter.png': 'Bell'},
    'Guard': {'City/Guards/Accessories/Guard_Shoulder_Heavy.png': 'Shoulder_L', 'City/Guards/Accessories/Guard_Waist_Crest.png': 'Torso',
              'City/Guards/Accessories/Guard_Plate_Damaged.png': 'Torso'},
}
# Codex's Narrative pose of the flower: (dx, dy, its angle, the arm, the arm's angle) as in build_package.village_comp
PROP_POSE = {'Lumen_Flower': (-54, -73, 20.0, 'Arm_R', -12.0)}
# Codex's parents that are not pieces of the rig
PARENT_FIX = {('Luma', 'Neck'): 'Torso', ('Sira', 'Neck'): 'Neck_Petal', ('Citizen', 'Body'): 'Face_Neutral'}


def stem(f):
    return Path(f).stem


def alpha_box(im, level=12):
    return im.split()[3].point(lambda v: 255 if v > level else 0).getbbox()


rigs_out = []
summary = []
for rig, cfg in RIGS.items():
    dy = cfg['dy']
    folder = OUT / rig
    folder.mkdir(parents=True, exist_ok=True)
    entries = []   # (file, id, bone parent, pivot canvas px, image, order, variantOf, kind)
    base_ids = set(cfg['base'])
    for order, name in enumerate(cfg['base']):
        rel = f"{cfg['dir']}/{name}.png"
        entries.append(dict(rel=rel, id=name, kind='base', order=order, dy=dy))
    for rel, of in VARIANTS.get(rig, {}).items():
        entries.append(dict(rel=rel, id=stem(rel), kind='variant', of=of, order=cfg['base'].index(of), dy=dy))
    for i, (rel, bone) in enumerate(EXTRAS.get(rig, {}).items()):
        entries.append(dict(rel=rel, id=stem(rel), kind='prop' if rig == 'Luma' else 'accessory', bone=bone,
                            order=len(cfg['base']) + 1 + i, dy=0))

    # canvas placement of every piece (top-left origin, like the compositions)
    for e in entries:
        m = by_file[e['rel']]
        im = Image.open(SRC / e['rel']).convert('RGBA')
        bx, by = m['reference_box_px'][0] - 8, m['reference_box_px'][1] - 8 + e['dy']
        src_pivot = m['pivot_local_px']
        if e['kind'] == 'variant':   # turns on the joint of the piece it replaces (same box)
            src_pivot = by_file[f"{cfg['dir']}/{e['of']}.png"]['pivot_local_px']
        e.update(im=im, left=bx, top=by, jx=bx + src_pivot[0], jy=by + src_pivot[1], codex_parent=m['parent'],
                 codex_order=m['sorting_order'])

    # the figure: union of the base pieces' opaque pixels
    L = T = 10 ** 9
    R = B = -10 ** 9
    for e in entries:
        if e['kind'] != 'base':
            continue
        l, t, r, b = alpha_box(e['im'], 40)
        L, T, R, B = min(L, e['left'] + l), min(T, e['top'] + t), max(R, e['left'] + r), max(B, e['top'] + b)
    FH = float(B - T)
    CX = (L + R) / 2.0
    scale = min(1.0, DENSITY * cfg['height'] / FH)

    parts = []
    for e in entries:
        im = e['im']
        l, t, r, b = alpha_box(im, 4)
        l, t, r, b = max(0, l - 4), max(0, t - 4), min(im.width, r + 4), min(im.height, b + 4)
        crop = im.crop((l, t, r, b))
        w = max(4, round(crop.width * scale))
        h = max(4, round(crop.height * scale))
        out = crop.resize((w, h), Image.Resampling.LANCZOS)
        out.save(folder / (e['id'] + '.png'), optimize=True)
        # joint inside the cropped piece (bottom-left based) and in figure units
        px = (e['jx'] - e['left'] - l) / crop.width
        py = 1.0 - (e['jy'] - e['top'] - t) / crop.height
        if e['kind'] == 'base':
            parent = e['codex_parent']
            if (rig, parent) in PARENT_FIX:
                parent = PARENT_FIX[(rig, parent)]
            elif parent == 'Root':
                parent = None
            elif parent not in base_ids:
                raise ValueError(f'{rig}: unknown parent {parent} of {e["id"]}')
        elif e['kind'] == 'variant':
            parent = None
        else:
            parent = e['bone']
        fx, fy, rot = (e['jx'] - CX) / FH, (B - e['jy']) / FH, 0.0
        if e['id'] in PROP_POSE:
            # Codex composes the flower in the hand with the arm turned (Narrative pose): bring it back to the arm's
            # rest frame so it stays in the hand however the rig turns the arm
            dx, dy, ang, arm, arm_ang = PROP_POSE[e['id']]
            arm_e = next(a for a in entries if a['id'] == arm)
            wx, wy = (e['jx'] + dx - CX) / FH, (B - (e['jy'] + dy)) / FH
            ax, ay = (arm_e['jx'] - CX) / FH, (B - arm_e['jy']) / FH
            c, s_ = math.cos(math.radians(-arm_ang)), math.sin(math.radians(-arm_ang))
            vx, vy = wx - ax, wy - ay
            fx, fy, rot = ax + c * vx - s_ * vy, ay + s_ * vx + c * vy, ang - arm_ang
        parts.append(dict(id=e['id'], kind=e['kind'], of=e.get('of', ''), parent=parent or '',
                          x=round(fx, 5), y=round(fy, 5), rot=rot,
                          pivotX=round(px, 4), pivotY=round(py, 4), h=round(crop.height / FH, 5), order=e['order'],
                          source=e['rel']))
    # variants inherit the parent of the piece they replace
    pmap = {p['id']: p['parent'] for p in parts}
    for p in parts:
        if p['kind'] == 'variant':
            p['parent'] = pmap[p['of']]
    rigs_out.append(dict(id=rig, figurePx=FH, width=round((R - L) / FH, 4), referenceHeight=cfg['height'], parts=parts))
    summary.append(f"{rig:8s} figure {FH:.0f}px  scale {scale:.3f}  pieces {len(parts)}  width/height {(R - L) / FH:.2f}")

with open(OUT / 'npc_rigs.json', 'w', encoding='utf-8') as fh:
    json.dump(dict(source='09_docs/NPC_Redesign (Codex, 2026-12-05)', rigs=rigs_out), fh, indent=1, ensure_ascii=False)

# portraits: the village people by mood, the city by role (the old portrait.png files stay as the fallback)
for name in ('Luma', 'Daren', 'Sira', 'Orven'):
    dest = RES / name / 'expressions'
    dest.mkdir(parents=True, exist_ok=True)
    for f in sorted((SRC / 'Dialogue_Portraits' / name).glob('*.png')):
        shutil.copyfile(f, dest / f.name)
dest = OUT / 'City' / 'portraits'
dest.mkdir(parents=True, exist_ok=True)
for f in sorted((SRC / 'Dialogue_Portraits' / 'City').glob('*.png')):
    shutil.copyfile(f, dest / f.name)

print('\n'.join(summary))
