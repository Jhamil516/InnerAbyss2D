"""Prepares the articulated rigs of the regional enemies of the Act II (Bosque Respirante) and of the Raíz Enferma.

Source : 09_docs/Enemies_Act2_Redesign/Production_Assets/<Species>/*.png  (never modified)
Output : Assets/_InnerAbyss2D/Resources/Enemies/act2_rig/<rig>/<Part>.png   (+ _n via make_normals.py)
         Assets/_InnerAbyss2D/Resources/Enemies/act2_rig/enemy_rigs.json

Same layout rule as the Act I script (prepare_act1_enemy_rigs.py, whose helpers it reuses): Codex's review
composition (piece fitted into its PLACEMENT box and centred; joint = suggested pivot, top-left based), joints
exported in figure units (figure height 1, x = 0 at the centre, y = 0 at the lowest opaque pixel of the base pieces).
Technical fixes on the copies only (FADES, OFFSET, REORDER, PIVOT); originals untouched.
Run with the isolated tools venv:  <venv>/Scripts/python.exe -I prepare_act2_enemy_rigs.py [--preview out.png]
"""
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
SRC = ROOT / '09_docs/Enemies_Act2_Redesign/Production_Assets'
OUT = ROOT / 'Assets/_InnerAbyss2D/Resources/Enemies/act2_rig'
DENSITY = 230.0

SPECIES = {   # rig id: (Codex folder, world height of the current profile)
    'a2_sporeling': ('Esporita_Errante', 1.05), 'a2_volatile': ('Medusa_Volatil', 1.35), 'a2_guardian': ('Guardian_Alveolar', 1.75),
    'a2_tracker': ('Rastreador_del_Bosque', 1.45), 'a2_burst': ('Entidad_Explosiva', 1.30), 'a2_mushroom': ('Hongo_del_Bosque', 1.20),
    'a2_root': ('Raiz_Enferma', 2.85),
}

PARTS = {
"Esporita_Errante": [
 ("Torso", "Root", (.50,.50),0,"masa central respiratoria"),
 ("Cabeza", "Torso", (.22,.52),12,"orientación y antenas cortas"),
 ("Rostro_Ojos", "Cabeza", (.48,.50),20,"expresión y foco de mirada"),
 ("Organo_Cian", "Torso", (.50,.50),13,"luz interna moderada"),
 ("Petalo_Superior_Izq", "Torso", (.88,.70),-5,"estabilizador posterior superior"),
 ("Petalo_Superior_Der", "Torso", (.13,.69),8,"estabilizador anterior superior"),
 ("Petalo_Inferior_Izq", "Torso", (.80,.20),-4,"estabilizador posterior inferior"),
 ("Petalo_Inferior_Der", "Torso", (.12,.24),7,"estabilizador anterior inferior"),
 ("Extremidad_Izq", "Torso", (.50,.10),-3,"apoyo y gesto posterior"),
 ("Extremidad_Der", "Torso", (.50,.10),9,"apoyo y gesto anterior"),
 ("Apendice_Izq", "Torso", (.84,.90),-7,"rastro flexible posterior"),
 ("Apendice_Der", "Torso", (.33,.90),10,"rastro flexible anterior"),
],
"Medusa_Volatil": [
 ("Cuerpo_Semilla", "Root", (.46,.51),0,"silueta horizontal aerodinámica"),
 ("Nucleo_Ojo", "Cuerpo_Semilla", (.50,.50),18,"foco cian de dirección"),
 ("Cresta_Dorsal", "Cuerpo_Semilla", (.50,.83),8,"perfil superior tipo hoja"),
 ("Membrana_Ventral", "Cuerpo_Semilla", (.48,.18),7,"cierre ventral de contracción"),
 ("Petalo_Sup_Frontal", "Cuerpo_Semilla", (.13,.72),12,"ala principal anterior"),
 ("Petalo_Sup_Posterior", "Cuerpo_Semilla", (.85,.70),-6,"ala principal posterior"),
 ("Petalo_Inf_Frontal", "Cuerpo_Semilla", (.14,.20),11,"ala inferior anterior"),
 ("Petalo_Inf_Posterior", "Cuerpo_Semilla", (.85,.22),-5,"ala inferior posterior"),
 ("Tentaculo_Corto_Izq", "Cuerpo_Semilla", (.80,.18),-7,"arrastre secundario posterior"),
 ("Tentaculo_Corto_Der", "Cuerpo_Semilla", (.20,.18),9,"arrastre secundario anterior"),
 ("Cola_Proximal", "Cuerpo_Semilla", (.90,.50),-9,"estela articulada"),
 ("Cola_Punta", "Cola_Proximal", (.10,.52),-8,"remate de picado"),
],
"Guardian_Alveolar": [
 ("Torso_Compacto", "Root", (.50,.68),0,"masa defensiva principal"),
 ("Cabeza", "Torso_Compacto", (.32,.78),18,"ojo y orientación"),
 ("Coraza_Posterior", "Torso_Compacto", (.50,.65),-10,"placa protectora posterior"),
 ("Organo_Cian", "Torso_Compacto", (.50,.50),12,"foco biológico del pecho"),
 ("Brazo_Frontal_Superior", "Torso_Compacto", (.50,.13),13,"hombro del escudo"),
 ("Brazo_Frontal_Antebrazo", "Brazo_Frontal_Superior", (.28,.20),14,"extensión del escudo"),
 ("Mano_Frontal", "Brazo_Frontal_Antebrazo", (.25,.45),26,"agarre visible sobre la empuñadura"),
 ("Brazo_Posterior_Superior", "Torso_Compacto", (.50,.13),-8,"hombro lejano"),
 ("Brazo_Posterior_Antebrazo", "Brazo_Posterior_Superior", (.22,.26),-7,"antebrazo lejano"),
 ("Mano_Posterior", "Brazo_Posterior_Antebrazo", (.20,.45),-6,"dedos de apoyo"),
 ("Pierna_Frontal_Muslo", "Torso_Compacto", (.50,.11),5,"primer tramo de apoyo"),
 ("Pierna_Frontal_Pantorrilla", "Pierna_Frontal_Muslo", (.48,.12),6,"segundo tramo de apoyo"),
 ("Pie_Frontal", "Pierna_Frontal_Pantorrilla", (.35,.25),7,"pie delantero"),
 ("Pierna_Posterior_Muslo", "Torso_Compacto", (.50,.11),-5,"muslo lejano"),
 ("Pierna_Posterior_Inferior", "Pierna_Posterior_Muslo", (.45,.12),-4,"pierna y pie lejanos"),
 ("Escudo_Hoja", "Mano_Frontal", (.14,.50),25,"escudo independiente con empuñadura"),
],
"Rastreador_del_Bosque": [
 ("Cuerpo", "Root", (.48,.61),0,"caparazón ancho y bajo"),
 ("Cabeza_Sensor", "Cuerpo", (.18,.52),18,"fauces y ojo cian"),
 ("Placa_Dorsal", "Cuerpo", (.50,.76),8,"volumen superior"),
 ("Organo_Cian", "Cabeza_Sensor", (.50,.50),19,"foco de detección"),
 ("Pata_Frontal_Cerca_Superior", "Cuerpo", (.25,.12),13,"primer tramo de pata frontal cercana"),
 ("Pata_Frontal_Cerca_Inferior", "Pata_Frontal_Cerca_Superior", (.25,.16),14,"punta frontal cercana"),
 ("Pata_Frontal_Lejos_Superior", "Cuerpo", (.22,.14),-8,"pata frontal lejana"),
 ("Pata_Frontal_Lejos_Inferior", "Pata_Frontal_Lejos_Superior", (.26,.14),-7,"punta frontal lejana"),
 ("Pata_Trasera_Cerca_Superior", "Cuerpo", (.80,.16),11,"primer tramo de pata trasera cercana"),
 ("Pata_Trasera_Cerca_Inferior", "Pata_Trasera_Cerca_Superior", (.25,.14),12,"punta trasera cercana"),
 ("Pata_Trasera_Lejos_Superior", "Cuerpo", (.81,.16),-10,"pata trasera lejana"),
 ("Pata_Trasera_Lejos_Inferior", "Pata_Trasera_Lejos_Superior", (.25,.14),-9,"punta trasera lejana"),
],
"Entidad_Explosiva": [
 ("Base_Raices", "Root", (.50,.82),-10,"anclaje inmóvil al suelo"),
 ("Saco_Principal", "Base_Raices", (.50,.60),0,"esfera de peligro y respiración"),
 ("Nucleo_Brillante", "Saco_Principal", (.50,.50),18,"luz central de carga"),
 ("Corona_Central", "Saco_Principal", (.50,.75),8,"collar floral alrededor del saco"),
 ("Petalo_Superior_Izq", "Corona_Central", (.87,.79),10,"corona articulada posterior"),
 ("Petalo_Superior_Der", "Corona_Central", (.11,.78),11,"corona articulada anterior"),
 ("Petalo_Inferior_Izq", "Corona_Central", (.85,.23),-4,"pétalo bajo posterior"),
 ("Petalo_Inferior_Der", "Corona_Central", (.13,.24),9,"pétalo bajo anterior"),
 ("Membrana_Frontal", "Saco_Principal", (.18,.51),13,"apertura frontal de disparo"),
 ("Membrana_Posterior", "Saco_Principal", (.82,.51),-5,"contracción posterior"),
 ("Venas_Carga", "Saco_Principal", (.50,.50),20,"señal independiente de energía"),
 ("Espora_Proyectil", "VFX_Root", (.50,.50),24,"referencia visual del disparo existente"),
],
"Hongo_del_Bosque": [
 ("Sombrero", "Root", (.50,.78),12,"silueta superior oscilante"),
 ("Tallo_Cuerpo", "Root", (.50,.65),0,"masa central respiratoria"),
 ("Laminas_Inferiores", "Sombrero", (.50,.20),10,"parte inferior del sombrero"),
 ("Base_Cuerpo", "Tallo_Cuerpo", (.50,.16),-1,"cadera y soporte de patas"),
 ("Pata_Frontal_Superior", "Base_Cuerpo", (.50,.12),7,"inicio de apoyo frontal"),
 ("Pata_Frontal_Inferior", "Pata_Frontal_Superior", (.35,.12),8,"pie frontal"),
 ("Pata_Trasera_Superior", "Base_Cuerpo", (.50,.12),-7,"inicio de apoyo posterior"),
 ("Pata_Trasera_Inferior", "Pata_Trasera_Superior", (.35,.12),-6,"pie posterior"),
 ("Membrana_Izq", "Sombrero", (.84,.76),-3,"fleco de sombrero posterior"),
 ("Membrana_Der", "Sombrero", (.15,.77),13,"fleco de sombrero anterior"),
 ("Apendice_Izq", "Base_Cuerpo", (.75,.16),-4,"sensor posterior"),
 ("Apendice_Der", "Base_Cuerpo", (.25,.16),9,"sensor anterior"),
],
"Raiz_Enferma": [
 ("Base_Anclada", "Root", (.50,.85),0,"anclaje del peligro ambiental"),
 ("Segmento_Proximal", "Base_Anclada", (.50,.87),4,"primer tramo grueso"),
 ("Segmento_Medio_A", "Segmento_Proximal", (.50,.80),5,"flexión intermedia primera"),
 ("Segmento_Medio_B", "Segmento_Medio_A", (.50,.78),6,"flexión intermedia segunda"),
 ("Segmento_Distal", "Segmento_Medio_B", (.50,.78),7,"tramo de alcance"),
 ("Punta", "Segmento_Distal", (.30,.76),8,"punta visual de golpe"),
 ("Membrana_Izq", "Segmento_Medio_A", (.80,.50),-3,"aleta enferma posterior"),
 ("Membrana_Der", "Segmento_Medio_B", (.18,.50),9,"aleta enferma anterior"),
 ("Brote_Advertencia", "Punta", (.50,.85),12,"aviso verde del golpe existente"),
 ("Fisuras_Enfermas", "Segmento_Proximal", (.50,.50),10,"enfermedad visible"),
 ("Destello_Impacto", "VFX_Root", (.50,.50),20,"efecto visual opcional del golpe"),
 ("Fragmento_Tejido", "VFX_Root", (.50,.50),19,"residuo visual sin nueva colisión"),
],
}

# x, y, maximum width, maximum height on 960x640 transparent review canvases.
# These are only assembly checks; Unity must re-estimate scale and pivots.
PLACEMENT = {
"Esporita_Errante": [
 (478,306,215,180),(570,286,175,150),(594,285,124,96),(478,320,100,85),
 (374,224,160,115),(585,212,165,112),(381,362,155,120),(580,364,155,120),
 (445,430,90,140),(547,426,90,140),(353,248,116,210),(630,215,113,213)],
"Medusa_Volatil": [
 (492,299,340,170),(581,290,88,88),(485,220,235,88),(504,355,210,90),
 (606,198,260,145),(372,197,245,130),(607,382,244,140),(380,378,235,135),
 (377,429,130,135),(602,429,130,135),(304,308,195,85),(183,302,165,70)],
"Guardian_Alveolar": [
 (477,306,248,226),(531,183,158,154),(425,267,230,192),(483,319,80,80),
 (584,334,110,132),(626,405,115,145),(687,424,95,80),(353,326,105,125),
 (328,398,100,130),(301,440,75,75),(538,457,108,126),(538,533,105,112),
 (545,594,104,72),(416,464,110,130),(416,552,105,125),(610,438,210,336)],
"Rastreador_del_Bosque": [
 (482,302,325,183),(647,302,157,149),(469,238,301,126),(652,304,74,75),
 (596,401,150,134),(631,505,133,190),(620,379,135,125),(678,473,115,180),
 (356,403,150,134),(327,507,130,190),(337,381,135,125),(277,473,115,180)],
"Entidad_Explosiva": [
 (496,538,270,153),(493,343,255,255),(493,331,120,120),(493,261,286,140),
 (381,230,214,177),(611,230,214,177),(380,413,197,155),(605,413,197,155),
 (578,355,180,160),(397,350,180,160),(493,344,242,242),(760,330,110,100)],
"Hongo_del_Bosque": [
 (487,239,340,181),(487,367,148,190),(486,303,263,101),(487,468,161,115),
 (565,478,112,121),(578,510,106,125),(401,477,112,121),(389,508,106,125),
 (366,312,190,86),(611,312,190,86),(357,428,92,100),(620,428,92,100)],
"Raiz_Enferma": [
 (464,513,300,137),(475,472,190,197),(480,366,184,194),(485,265,175,189),
 (489,179,156,185),(519,115,133,130),(365,315,170,141),(612,224,173,143),
 (520,124,130,120),(474,472,155,165),(603,114,145,100),(579,572,101,80)],
}

KIND = {
    'a2_burst': {'Venas_Carga': 'charged', 'Espora_Proyectil': 'seed'},
    'a2_root': {'Destello_Impacto': 'impact', 'Fragmento_Tejido': 'withered'},
}
FADES = {
    # the horn's hollow mouth: the continuous stalk enters it (drawn behind), the opening softened away
    'a2_root': [('Punta', .15, .35, .05, .15)],
    # the Hongo's limbs are hollow tubes: their mouths (now the joints, see ATTACH) softened into what they meet
    'a2_mushroom': [('Pata_Frontal_Superior', .22, .22, .05, .16), ('Pata_Trasera_Superior', .72, .22, .05, .16),
                    ('Pata_Frontal_Inferior', .33, .15, .06, .17), ('Pata_Trasera_Inferior', .18, .15, .06, .16),
                    ('Apendice_Izq', .78, .12, .04, .14), ('Apendice_Der', .20, .10, .05, .16)],
}
OFFSET = {
    'a2_burst': {'Base_Raices': (0, -46)},              # the roots meet the sac (Codex left a gap under it)
}
REORDER = {'a2_mushroom': {'Pata_Frontal_Inferior': 6, 'Pata_Trasera_Inferior': -8}}   # calves behind their thighs
PIVOT = {        # (rig, part) -> pivot override (top-left based)
    ('a2_root', 'Punta'): (.15, .35),       # the horn sits on the stalk by the centre of its mouth
}
# the automatic flat-disc removal (prepare_act1_enemy_rigs.cap_mask) only on the parts where it was checked: elsewhere it
# took eyes, cap spots and petal highlights for cut discs
AUTO_CAPS = {
    'a2_guardian': {'Brazo_Posterior_Antebrazo', 'Brazo_Posterior_Superior', 'Pierna_Frontal_Pantorrilla', 'Pierna_Posterior_Muslo'},
    'a2_mushroom': {'Apendice_Der', 'Apendice_Izq', 'Membrana_Izq'},
    'a2_sporeling': {'Torso'},
}
# parent overrides: the Mushroom's cap rides on its stalk (Codex left both at the root: the cap would float when it bends)
PARENT = {'a2_mushroom': {'Sombrero': 'Tallo_Cuerpo', 'Apendice_Izq': 'Tallo_Cuerpo', 'Apendice_Der': 'Tallo_Cuerpo'},   # side tendrils of the stalk
          # the Medusa's short tentacles hang from the tips of its lower petals (they follow each contraction)
          'a2_volatile': {'Tentaculo_Corto_Der': 'Petalo_Inf_Frontal', 'Tentaculo_Corto_Izq': 'Petalo_Inf_Posterior'},
          # the Entidad's lower petals grow from the sac's sides, not from the crown above it (the crown rises alone)
          'a2_burst': {'Petalo_Inferior_Izq': 'Saco_Principal', 'Petalo_Inferior_Der': 'Saco_Principal'}}
# pieces mirrored on the copy (the Guardian's leaf shield: its ring grip behind, the leaf in front of the body)
FLIP = {'a2_guardian': {'Escudo_Hoja'},
        'a2_mushroom': {'Pata_Frontal_Superior'}}      # the front thigh reaches forward (Codex drew both legs reaching back)
# a piece placed so that its point (uv, top-left based) sits on another piece's point; that point is its new pivot
ATTACH = {
    'a2_guardian': {'Escudo_Hoja': ((.18, .48), 'Mano_Frontal', (.58, .52)),    # the ring grip inside the hand's curl
                    # the back arm hung in three loose lumps: elbow end into the upper arm's knob, wrist into the forearm's end
                    'Brazo_Posterior_Antebrazo': ((.20, .26), 'Brazo_Posterior_Superior', (.22, .78)),
                    'Mano_Posterior': ((.18, .45), 'Brazo_Posterior_Antebrazo', (.84, .76))},
    # Codex laid the Hongo's legs and side tendrils loose around the body: each now hangs by its mouth from the hip
    # lobes of the base (thighs), from the lower thigh (calves) or from the stalk's sides (tendrils)
    'a2_mushroom': {'Pata_Frontal_Superior': ((.22, .22), 'Base_Cuerpo', (.84, .55)),
                    'Pata_Trasera_Superior': ((.72, .22), 'Base_Cuerpo', (.18, .55)),
                    'Pata_Frontal_Inferior': ((.33, .15), 'Pata_Frontal_Superior', (.66, .64)),
                    'Pata_Trasera_Inferior': ((.18, .15), 'Pata_Trasera_Superior', (.42, .64)),
                    'Apendice_Izq': ((.78, .12), 'Tallo_Cuerpo', (.14, .62)),
                    'Apendice_Der': ((.20, .10), 'Tallo_Cuerpo', (.86, .62))},
}


def build(rig, preview=None):
    folder, height = SPECIES[rig]
    parts = PARTS[folder]
    place = PLACEMENT[folder]
    kinds = KIND.get(rig, {})
    entries = []
    for i, (name, parent, piv, order, _desc) in enumerate(parts):
        piv = PIVOT.get((rig, name), piv)
        parent = PARENT.get(rig, {}).get(name, parent)
        im = Image.open(SRC / folder / (name + '.png')).convert('RGBA')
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
        x, y = x + ox, y + oy
        f = min(w / im.width, h / im.height)
        dw, dh = im.width * f, im.height * f
        left, top = x - dw / 2, y - dh / 2
        entries.append(dict(name=name, parent=parent, piv=piv, order=REORDER.get(rig, {}).get(name, order), im=im, f=f,
                            left=left, top=top, dw=dw, dh=dh, jx=left + piv[0] * dw, jy=top + piv[1] * dh, kind=kinds.get(name, 'base')))
    byname = {e['name']: e for e in entries}
    for name, (uv, target, tuv) in ATTACH.get(rig, {}).items():
        e, t = byname[name], byname[target]
        tx, ty = t['left'] + tuv[0] * t['dw'], t['top'] + tuv[1] * t['dh']
        e['left'], e['top'] = tx - uv[0] * e['dw'], ty - uv[1] * e['dh']
        e['piv'] = uv
        e['jx'], e['jy'] = tx, ty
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
    for e in entries:
        im = e['im']
        bb = im.getbbox()
        crop = im.crop(bb)
        tw = max(4, round(crop.width * e['f'] * scale))
        th = max(4, round(crop.height * e['f'] * scale))
        crop.resize((tw, th), Image.Resampling.LANCZOS).save(out_dir / (e['name'] + '.png'), optimize=True)
        px = (e['piv'][0] * im.width - bb[0]) / crop.width
        py = 1 - (e['piv'][1] * im.height - bb[1]) / crop.height
        # the lowest point of the piece (a foot's contact, the tip of a leg): the rigs plant it on the floor
        a = np.asarray(im.split()[-1]) > 128
        rows = np.nonzero(a.any(axis=1))[0]
        low = rows.max()
        band = a[max(rows.min(), low - max(2, (low - rows.min()) // 30)):low + 1]
        cols = np.nonzero(band.any(axis=0))[0]
        tipx = e['left'] + cols.mean() * e['f']
        tipy = e['top'] + low * e['f']
        out.append(dict(id=e['name'], parent='' if e['parent'] in ('Root', 'VFX_Root') else e['parent'], kind=e['kind'],
                        x=round((e['jx'] - CX) / FH, 5), y=round((B - e['jy']) / FH, 5),
                        pivotX=round(px, 4), pivotY=round(py, 4), h=round(crop.height * e['f'] / FH, 5), order=e['order'],
                        tipX=round((tipx - CX) / FH, 5), tipY=round((B - tipy) / FH, 5)))
    # the body's own joint: the rig is centred on it (not on the bounding box a shield or a tail stretch), so the
    # collider sits under the body
    root = next(q for q in out if not q['parent'])
    return dict(id=rig, worldHeight=height, figurePx=round(FH, 2), width=round((R - L) / FH, 4), centerX=root['x'], parts=out)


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
        d.text((jx + 7, jy - 6), e['name'][:18], fill=(255, 255, 0))
    return canvas


# ---------------------------------------------------------------------------------------------- the Raíz Enferma's stalk
# Codex's root segments are hollow curved tubes: stacked as pieces they showed their open mouths (circular gaps) and broke
# at every bend. The stalk is instead one continuous skinned strip (DiseasedRootRig2D bends it along its joints): its
# texture is Segmento_Medio_A unrolled along its own centre line (a corrected copy; the PNG is untouched), the mouths
# trimmed, mirrored once for length. Base_Anclada, Punta, Brote, membranes and fissures stay Codex's pieces.
STALK_SOURCE = ('Segmento_Medio_A', [(.10, .26), (.25, .13), (.45, .10), (.62, .2), (.72, .38), (.77, .55), (.82, .70), (.92, .82)])


def _catmull(pts, n):
    pts = np.array(pts, float)
    P = np.vstack([pts[0], pts, pts[-1]])
    out = []
    for i in range(1, len(P) - 2):
        p0, p1, p2, p3 = P[i - 1], P[i], P[i + 1], P[i + 2]
        for t in np.linspace(0, 1, n, endpoint=False):
            out.append(.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t ** 3))
    out.append(pts[-1])
    return np.array(out)


def _bilinear(a, x, y):
    h, w = a.shape[:2]
    x = np.clip(x, 0, w - 1.001)
    y = np.clip(y, 0, h - 1.001)
    x0, y0 = np.floor(x).astype(int), np.floor(y).astype(int)
    fx, fy = (x - x0)[..., None], (y - y0)[..., None]
    return a[y0, x0] * (1 - fx) * (1 - fy) + a[y0, x0 + 1] * fx * (1 - fy) + a[y0 + 1, x0] * (1 - fx) * fy + a[y0 + 1, x0 + 1] * fx * fy


def _smooth(a, r):
    return np.convolve(np.pad(a, r, mode='edge'), np.ones(2 * r + 1) / (2 * r + 1), mode='valid')


def unroll(name, uvpts, search=80, out_w=96, margin=.14, iters=3):
    """A curved tube straightened: cross-sections taken along its centre line (re-centred on the silhouette)."""
    im = np.asarray(Image.open(SRC / 'Raiz_Enferma' / (name + '.png')).convert('RGBA')).astype(float)
    h, w = im.shape[:2]
    alpha = im[..., 3:4]
    c = _catmull([(u * w, v * h) for u, v in uvpts], 40)
    for it in range(iters + 1):
        s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))])
        n = int(s[-1])
        ss = np.linspace(0, s[-1], n)
        cx, cy = np.interp(ss, s, c[:, 0]), np.interp(ss, s, c[:, 1])
        tx, ty = np.gradient(cx), np.gradient(cy)
        tl = np.hypot(tx, ty)
        nx, ny = -ty / tl, tx / tl
        k = np.arange(-search, search + 1, dtype=float)
        a = _bilinear(alpha, cx[:, None] + nx[:, None] * k, cy[:, None] + ny[:, None] * k)[..., 0] > 100
        lo, hi = np.zeros(n), np.zeros(n)
        for i in range(n):
            row = a[i]
            j = search
            if not row[j]:
                idx = np.nonzero(row)[0]
                if len(idx) == 0:
                    continue
                j = idx[np.argmin(abs(idx - search))]
            l = r = j
            while l > 0 and row[l - 1]:
                l -= 1
            while r < len(row) - 1 and row[r + 1]:
                r += 1
            lo[i], hi[i] = k[l], k[r]
        lo, hi = _smooth(lo, 12), _smooth(hi, 12)
        if it < iters:
            off = (lo + hi) / 2
            c = np.stack([cx + nx * off, cy + ny * off], 1)[::8]
    half, ctr = (hi - lo) / 2, (hi + lo) / 2
    t = np.linspace(-1 - margin, 1 + margin, out_w)
    K = ctr[:, None] + half[:, None] * t[None, :]
    return _bilinear(im, cx[:, None] + nx[:, None] * K, cy[:, None] + ny[:, None] * K)


def stalk_strip():
    name, pts = STALK_SOURCE
    strip = unroll(name, pts)
    n = strip.shape[0]
    strip = strip[int(n * .09):int(n * .91)]                        # the two hollow mouths cut away
    strip = np.concatenate([strip, strip[::-1]], 0)                 # mirrored once: seamless, twice as long
    # a vertical strip, its base at the bottom row: rows along the stalk, columns across it
    img = Image.fromarray(np.clip(strip, 0, 255).astype(np.uint8)).transpose(Image.Transpose.FLIP_TOP_BOTTOM)
    out = OUT / 'a2_root' / 'Tallo_Continuo.png'
    img.save(out, optimize=True)
    return img.size


if __name__ == '__main__':
    preview = [] if '--preview' in sys.argv else None
    rigs = [build(r, preview) for r in SPECIES]
    (OUT / 'enemy_rigs.json').write_text(json.dumps(dict(source='09_docs/Enemies_Act2_Redesign (Codex)', rigs=rigs), indent=1), encoding='utf-8')
    for r in rigs:
        print(f"{r['id']:13s} figure {r['figurePx']}px width {r['width']}  pieces {len(r['parts'])}")
    print('a2_root stalk strip', stalk_strip())
    if preview is not None:
        out = sys.argv[sys.argv.index('--preview') + 1]
        for rig, entries in preview:
            render(entries).save(out.replace('.png', f'_{rig}.png'))
