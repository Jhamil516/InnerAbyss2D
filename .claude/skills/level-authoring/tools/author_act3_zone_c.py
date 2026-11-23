"""Acto III — Ciudad de Carne, increment 3: Laboratorios Sepultados (C12–C17). Run after author_act3_zone_b.py.
Idempotent: elements tagged "_src": "act3c" are removed before re-adding.
Design: 09_docs/acto_3/INNER_ABYSS_Acto_III_Guion_Mapa_Claude.md §2, §4 (new abilities), §5 escenas 09–14.
  C12 Descenso Sellado       17.6–29.4 (x 416–436) — down from the clinic; Cero infiltrates the lower veil, a parallel
                             maintenance route runs above it (escena 09)
  C13 Foso de las Muestras   13.6–37.8 (x 436–456) — Sincronía puzzle: Cero infiltrates the sample veil, Kael turns the
                             pressure valve, both synchronise the sphincter (escena 10); behind it the lab junction
  C14 Archivo de Contención  floor 39.8 (x 432–462) — memory terminals: «Proyecto C-0» (escena 11), sanctuary
  C15 Torre de la División   39.8–66 (x 412–432) — Cero's triple jump (escena 12); the high ledge leads back to the sealed
                             lab of C09 (loop C09↔C15)
  C16 Cámara de Ruptura      floor 11.6 (x 447–480) — Cero's Ruptura orgánica (escena 13); fragile tissue opens a shortcut
                             to the sample pit
  C17 Sala de Intervenciones floor 21.6 (x 456–480) — Kael's Impacto de contención (escena 14); a fracturable plate drops
                             to C16 and an anchor opens the hatch up to the archive (loop C14↔C17)
Every ability room is reachable without the other two abilities (no softlock); C18 (next increment) checks all three.
usage: python author_act3_zone_c.py <path to SC_Act1_Prototype.json>"""
import json, sys

path = sys.argv[1]
d = json.loads(open(path, encoding='utf-8').read())
g = d['geometry']
TAG = 'act3c'
F11, F12, FP, FJ, F17, F16, F14, F15 = 29.4, 17.6, 13.6, 21.6, 21.6, 11.6, 39.8, 39.8


def strip(lst):
    return [x for x in (lst or []) if not (isinstance(x, dict) and x.get('_src') == TAG)]


def t(x):
    x['_src'] = TAG
    return x


for key in ('solids', 'platforms', 'movers', 'decor', 'doors', 'gates', 'valves', 'killZones', 'acid', 'pulses'):
    g[key] = strip(g.get(key))
g['cave']['carves'] = strip(g['cave']['carves'])
for key in ('areas', 'rooms', 'links', 'entries', 'dialogues', 'objectives', 'enemies'):
    d[key] = strip(d.get(key))

# ------------------------------------------------------------------ open the districts towards the labs
def drop_solid(src, x0, x1, top, bottom):
    g['solids'] = [s for s in g['solids'] if not (s.get('_src') == src and abs(s['x0'] - x0) < .01 and abs(s['x1'] - x1) < .01
                                                   and abs(s['top'] - top) < .01 and abs(s['bottom'] - bottom) < .01)]
drop_solid('act3b', 414.0, 416.0, 36.8, 29.4)      # C11 east wall → the way down to C12
drop_solid('act3b', 410.0, 412.0, 60.0, 37.8)      # C09 east wall → opening at the lab ledge (C15)
d['entries'] = [e for e in d['entries'] if e.get('id') not in ('act3.block.c12', 'act3.block.c15')]
for a in d['areas']:
    if a['id'] == 'act3.area.districts':
        a['maxX'] = 414.0
d['areas'].append(t({'id': 'act3.area.labs', 'name': 'Laboratorios Sepultados', 'minX': 414.0, 'maxX': 520.0,
                     'color': '#63D3D6', 'rockTint': '#E6ECFF', 'terrain': 'act3', 'backdropMix': 0.7, 'tendrils': '#8361B6'}))
for s in d['sectors']:
    if s['id'] == 'act3.sector.city':
        s['x'], s['y'], s['w'], s['h'] = 306, 7, 178, 63

# ------------------------------------------------------------------ rooms and links
rooms = [
    ('a3c12', 'C12 · Descenso Sellado', 416.0, 436.0, 17.0, 33.0),
    ('a3c13', 'C13 · Foso de las Muestras', 436.0, 456.0, 13.0, 37.8),
    ('a3c14', 'C14 · Archivo de Contención', 432.0, 462.0, 39.6, 46.0),
    ('a3c15', 'C15 · Torre de la División', 401.0, 432.0, 39.6, 66.6),
    ('a3c16', 'C16 · Cámara de Ruptura', 447.2, 480.0, 11.0, 20.8),
    ('a3c17', 'C17 · Sala de Intervenciones', 456.0, 480.0, 21.0, 33.4),
]
for rid, name, x0, x1, y0, y1 in rooms:
    d['rooms'].append(t({'id': rid, 'name': name, 'area': 'city', 'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1}))
for a, b, kind, flag in (('a3c11', 'a3c12', 'path', None), ('a3c12', 'a3c13', 'path', None),
                         ('a3c13', 'a3c14', 'vertical', 'act3.gate.sample_sphincter'), ('a3c13', 'a3c17', 'path', 'act3.gate.sample_sphincter'),
                         ('a3c13', 'a3c16', 'path', 'act3.gate.sample_sphincter'), ('a3c14', 'a3c15', 'path', None),
                         ('a3c09', 'a3c15', 'shortcut', 'ability.triple_jump'), ('a3c16', 'a3c17', 'shortcut', 'act3.gate.intervention_plate'),
                         ('a3c14', 'a3c17', 'shortcut', 'act3.anchor.intervention'), ('a3c12', 'a3c16', 'shortcut', 'act3.gate.sample_fragile')):
    link = {'a': a, 'b': b, 'kind': kind}
    if flag: link['requiresFlag'] = flag
    d['links'].append(t(link))

# ------------------------------------------------------------------ tissue
S = lambda x0, x1, top, bottom: g['solids'].append(t({'x0': x0, 'x1': x1, 'top': top, 'bottom': bottom}))
P = lambda x0, x1, top, kind: g['platforms'].append(t({'x0': x0, 'x1': x1, 'top': top, 'kind': kind}))
# C12
S(416.0, 420.0, F11, F12)          # the ledge from the clinic (C12 west wall)
S(420.0, 436.0, F12, 9.6)          # C12 floor
S(412.0, 432.0, F15, 33.0)         # C12 vault = floor of the Torre de la División
for x0, x1, top in ((420.4, 422.4, 27.2), (423.0, 425.0, 25.2), (426.0, 428.0, 23.2), (429.0, 431.0, 21.2)):
    P(x0, x1, top, 'nodule')       # down into the sealed descent
for x0, x1 in ((423.0, 426.0), (428.0, 431.0)):
    P(x0, x1, 29.6, 'membrane')    # the maintenance route above it
S(432.0, 440.0, F11, 28.4)         # maintenance ledge into the top of the pit
# C13: the sample pit (west) and the lab junction (east), split by a wall with two gates
S(436.0, 456.0, FP, 9.6)           # pit and junction floor
S(432.0, 446.0, F14, 33.0)         # mass over the pit (under the archive)
S(446.0, 447.2, FJ, 16.6)          # divider (fragile gate below it, 13.6–16.6)
S(446.0, 447.2, 37.8, 26.4)        # divider (sync sphincter below it, 21.6–26.4)
S(442.0, 446.0, FJ, 20.8)          # pit mid ledge (in front of the sphincter)
S(447.2, 456.0, FJ, 20.8)          # junction mid floor: lower half → C16, upper half → C17 / C14
for x0, x1, top in ((441.0, 443.0, 25.4), (437.0, 439.0, 21.4), (438.6, 440.8, 17.4), (441.0, 442.4, 19.4)):
    P(x0, x1, top, 'nodule')       # down (and back up) the pit
S(436.0, 441.0, 16.0, 15.6)        # roof of the sample niche (the veil seals only the niche)
for x0, x1, top in ((452.0, 454.4, 23.8), (449.0, 451.4, 25.8), (452.0, 454.4, 27.8), (449.0, 451.4, 29.8),
                    (452.0, 454.4, 31.8), (449.0, 451.4, 33.8), (452.0, 454.4, 35.8), (449.0, 451.4, 37.6)):
    P(x0, x1, top, 'membrane' if top > 30 else 'nodule')   # junction climb to the archive
# C14
S(432.0, 448.6, F14, 37.8)         # archive floor (west of the junction opening)
P(448.6, 455.0, F14, 'membrane')   # the junction opens into the archive floor (one-way)
S(455.0, 457.9, F14, 37.8)
S(460.1, 462.0, F14, 37.8)
S(434.0, 462.0, 48.0, 46.0)        # archive vault
S(462.0, 464.0, 48.0, 37.8)        # archive east wall
# C17 (under the archive, east of the junction) and its hatch shaft
S(456.0, 457.9, 37.8, 33.4)
S(460.1, 482.0, 37.8, 33.4)          # C17 vault (a slab of 4.4 u under the archive, not 8)
S(456.0, 468.5, F17, 19.6)         # C17 floor west of the fracturable plate
S(471.5, 480.0, F17, 19.6)         # … and east of it
S(480.0, 482.0, 37.8, 9.6)         # C16/C17 east wall
for top in (31.4, 33.2, 35.2, 37.2):
    P(458.1, 459.9, top, 'membrane')   # hatch shaft (C17 → C14 once the anchor has woken)
# C16
S(456.0, 480.0, F16, 9.6)          # C16 floor (one step below the junction)
# C15: the tower
S(410.0, 412.0, 55.4, 37.8)        # C09 east wall below the lab ledge (kept)
S(401.0, 418.0, 56.4, 55.4)        # the lab corridor / high ledge (C09 ↔ C15): triple jump from the balcony
S(410.0, 412.0, 68.0, 60.0)        # tower west wall above the corridor
S(432.0, 434.0, 68.0, 46.0)        # tower east wall above the archive
S(410.0, 434.0, 68.0, 66.6)        # tower vault
for x0, x1, top, kind in ((414.0, 417.0, 41.8, 'nodule'), (419.0, 422.0, 43.8, 'membrane'), (424.0, 427.0, 45.8, 'nodule'),
                          (420.0, 423.0, 47.8, 'membrane')):
    P(x0, x1, top, kind)
S(424.0, 431.0, 49.8, 49.0)        # the division balcony (escena 12)
S(425.4, 431.0, 62.4, 61.6)        # high niche (triple jump from the corridor)

# gates: the lower veil of C12, the sample pit puzzle, the lab ability gates
G = g['gates'].append
G(t({'id': 'act3.gate.lab_veil', 'kind': 'dense', 'x': 435.0, 'y': F12, 'h': 3.6, 'w': 1.0}))
G(t({'id': 'act3.gate.sample_veil', 'kind': 'dense', 'x': 440.6, 'y': FP, 'h': 2.0, 'w': 0.8}))
G(t({'id': 'act3.gate.sample_sphincter', 'kind': 'sync', 'x': 446.6, 'y': FJ, 'h': 4.8, 'w': 1.2,
     'requires': 'act3.gate.sample_veil&act3.valve.pressure',
     'hint': 'El esfínter de muestras late a dos ritmos: Cero debe infiltrar el velo del fondo y Kael contener la presión de la válvula.'}))
G(t({'id': 'act3.gate.sample_fragile', 'kind': 'fragile', 'x': 446.6, 'y': FP, 'h': 3.0, 'w': 1.2}))
G(t({'id': 'act3.gate.focus_fragile', 'kind': 'fragile', 'x': 477.4, 'y': F16, 'h': 3.2, 'w': 1.0}))
G(t({'id': 'act3.gate.intervention_plate', 'kind': 'fracture', 'x': 470.0, 'y': 20.8, 'h': 0.8, 'w': 3.0}))
G(t({'id': 'act3.anchor.intervention', 'kind': 'anchor', 'x': 478.6, 'y': F17, 'h': 1.2, 'w': 0.8}))
g['doors'].append(t({'id': 'act3.door.archive_hatch', 'x': 459.0, 'y': F14, 'w': 2.2, 'horizontal': True, 'flags': ['act3.anchor.intervention'],
                     'label': 'Una escotilla sellada por un anclaje de contención.',
                     'openMessage': 'El anclaje despierta: la escotilla entre la Sala de Intervenciones y el Archivo se abre.'}))
g['valves'].append(t({'id': 'act3.valve.pressure', 'x': 438.6, 'y': F11, 'label': 'Contener la presión del canal de muestras',
                      'message': 'La presión se contiene. El esfínter de muestras late un poco más fuerte.'}))
for x0, x1, y0, y1, rnd in ((416.0, 436.2, 17.8, 33.0, 1.6), (436.0, 456.2, 13.8, 33.0, 1.4), (432.0, 462.2, 40.0, 46.0, 1.6),
                            (412.0, 432.2, 40.0, 66.6, 2.4), (447.2, 480.2, 11.8, 20.8, 1.4), (456.0, 480.2, 21.8, 33.4, 1.6)):
    g['cave']['carves'].append(t({'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1, 'round': rnd}))

# ------------------------------------------------------------------ entries
E = d['entries'].append
L = lambda s, x: {'speaker': s, 'text': x}
E(t({'type': 'checkpoint', 'id': 'act3.cp.descent', 'x': 430.6, 'y': F12}))
E(t({'type': 'checkpoint', 'id': 'act3.cp.pit', 'x': 433.8, 'y': F11}))
E(t({'type': 'sanctuary', 'id': 'act3.sanctuary.archive', 'label': 'Archivo de Contención', 'x': 437.4, 'y': F14, 'style': 'shrine_petals'}))
E(t({'type': 'checkpoint', 'id': 'act3.cp.tower', 'x': 416.4, 'y': F15}))
E(t({'type': 'checkpoint', 'id': 'act3.cp.rupture', 'x': 459.0, 'y': F16}))
E(t({'type': 'checkpoint', 'id': 'act3.cp.intervention', 'x': 461.4, 'y': F17}))
E(t({'type': 'mutagen', 'id': 'act3.mutagen.sample', 'x': 437.6, 'y': 14.2, 'amount': 2}))           # behind the sample veil
E(t({'type': 'capacity_energy', 'id': 'act3.capacity.tower', 'x': 428.4, 'y': 63.0}))               # high niche of the tower
E(t({'type': 'mutagen', 'id': 'act3.mutagen.focus', 'x': 479.0, 'y': 12.2, 'amount': 3}))           # behind the focus wall
E(t({'type': 'node_health', 'id': 'act3.node.archive', 'x': 452.0, 'y': F14}))
E(t({'type': 'blocked', 'id': 'act3.block.c18', 'label': 'C18 · Conducto de las Tres Llaves', 'x': 433.0, 'y': 60.0}))
E(t({'type': 'blocked', 'id': 'act3.block.c18b', 'label': 'C18 · Conducto de las Tres Llaves', 'x': 463.0, 'y': 40.6}))

# ------------------------------------------------------------------ enemies
N = d['enemies'].append
N(t({'kind': 'fragment', 'profile': 'a3_fragment', 'x': 466.0, 'y': F16, 'health': 4, 'zone': 2.2}))
N(t({'kind': 'fragment', 'profile': 'a3_blade', 'variant': 'agile', 'x': 444.0, 'y': F14, 'health': 5, 'zone': 2.4}))
N(t({'kind': 'immune', 'profile': 'a3_patroller', 'x': 464.4, 'y': F17, 'health': 7, 'zone': 2.0}))
N(t({'kind': 'parasite', 'x': 426.0, 'y': 22.4, 'zone': 2.4, 'health': 3}))

# ------------------------------------------------------------------ scenes 09–14
D = d['dialogues'].append
D(t({'id': 'A3_LabEntranceOpen', 'x': 432.8, 'y': 19.4, 'w': 1.6, 'h': 3.4, 'autosave': True, 'lines': [
    L('Cero', 'La membrana me deja pasar.'), L('Kael', 'Es extraño. Ten cuidado.'),
    L('Kael', 'Hay una ruta de mantenimiento por arriba. Nos vemos al otro lado.')]}))
D(t({'id': 'act3.dialogue.samples', 'x': 434.6, 'y': 31.0, 'w': 1.6, 'h': 3.4, 'lines': [
    L('Kael', 'Una válvula contiene la presión del canal; el velo del fondo guarda las muestras.'),
    L('Cero', 'Entonces cada uno a lo suyo... y luego juntos.')]}))
D(t({'id': 'A3_ArchiveFragmentsRead', 'x': 444.0, 'y': 41.6, 'w': 1.6, 'h': 3.4, 'autosave': True, 'lines': [
    L('Registro', '«...Proyecto C-0... muestra de intervención...»'), L('Registro', '«...agente sintético... respuesta inmunológica...»'),
    L('Cero', 'C... cero... ¿será una coincidencia?'), L('Kael', 'No saltemos a conclusiones.'),
    L('Cero', 'Entonces encontraremos el registro completo.')]}))
D(t({'id': 'CeroTripleJumpUnlocked', 'x': 427.6, 'y': 51.6, 'w': 1.6, 'h': 3.4, 'autosave': True, 'grantFlag': 'ability.triple_jump',
     'message': 'TRIPLE SALTO — Cero puede saltar una vez más en el aire.', 'lines': [
    L('Cero', 'El aire aquí... me empuja hacia arriba.'), L('Kael', 'No sabía que podías hacer eso.'), L('Cero', 'Yo tampoco.')]}))
D(t({'id': 'CeroOrganicRuptureUnlocked', 'x': 473.0, 'y': 13.4, 'w': 1.6, 'h': 3.4, 'autosave': True, 'unlockPower': 'cero.rupture',
     'message': 'RUPTURA ORGÁNICA — Cero (3): carga y estalla; rompe el tejido frágil. Cuesta 2 de energía.', 'lines': [
    L('Cero', 'Este foco... reacciona a mí.'), L('Kael', 'Cero, apártate de él.'), L('Cero', 'No. Me está enseñando algo.')]}))
D(t({'id': 'act3.dialogue.rupture_mark', 'x': 476.2, 'y': 13.4, 'w': 1.6, 'h': 3.4, 'requiresFlag': 'act3.gate.focus_fragile', 'lines': [
    L('Cero', 'Abrió el paso...'), L('Kael', 'Y dañó el tejido.'), L('Cero', 'Puedo aprender a controlarlo.'), L('Kael', 'Eso espero.')]}))
D(t({'id': 'KaelContainmentImpactUnlocked', 'x': 466.6, 'y': 23.4, 'w': 1.6, 'h': 3.4, 'autosave': True, 'unlockPower': 'kael.containment_impact',
     'message': 'IMPACTO DE CONTENCIÓN — Kael (3): golpe descendente; quiebra placas y despierta anclajes. Cuesta 2 de energía.', 'lines': [
    L('Kael', 'Este sistema de defensa... me reconoce.'), L('Kael', 'Contener también puede abrir caminos.'),
    L('Cero', 'Entonces seguimos necesitándonos.'), L('Kael', 'Eso nunca estuvo en duda.')]}))
d['objectives'].append(t({'id': 'act3.obj.labs', 'text': 'Busca los laboratorios bajo la ciudad', 'x': 432.8, 'y': F12,
                          'doneFlag': 'A3_LabEntranceOpen', 'requires': 'A3_ClinicVisited'}))
d['objectives'].append(t({'id': 'act3.obj.samples', 'text': 'Abre el esfínter del Foso de las Muestras juntos', 'x': 446.6, 'y': FJ,
                          'doneFlag': 'act3.gate.sample_sphincter', 'requires': 'A3_LabEntranceOpen'}))
d['objectives'].append(t({'id': 'act3.obj.archive', 'text': 'Lee los registros del Archivo de Contención', 'x': 444.0, 'y': F14,
                          'doneFlag': 'A3_ArchiveFragmentsRead', 'requires': 'act3.gate.sample_sphincter'}))

# ------------------------------------------------------------------ dressing: cold labs of human origin, stylised
Dec = g['decor'].append
A3 = 'act3/'
for x, y, style, h, flip, col, order in (
        (424.0, F12, 'capsule_tall', 1.8, 1, '#D8FFFF', -8), (433.6, F12, 'crystal_cluster', 1.0, -1, '#E8FFFF', -4),
        (437.6, FP, 'capsules', 1.4, 1, '#E0FFFF', -9), (452.0, FP, 'capsule_tall', 1.6, -1, '#D0FFFF', -8),
        (440.0, F14, 'window_lab', 2.6, 1, '#C8F4FF', -14), (448.4, F14, 'capsules', 1.7, 1, '#E8FFFF', -8),
        (456.4, F14, 'window_lab', 2.4, -1, '#C8F4FF', -14), (434.6, F14, 'lamp_violet', 2.0, 1, '#FFFFFF', -8),
        (416.0, F15, 'lamp_violet', 1.8, 1, '#FFFFFF', -8), (429.6, 49.8, 'crystal_cluster', 1.1, -1, '#E8FFFF', -4),
        (474.0, F16, 'crystal_cluster', 1.4, 1, '#C8FFB0', -4), (476.4, F16, 'capsule_tall', 1.7, -1, '#C8FFB8', -9),
        (466.0, F17, 'window_lab', 2.4, 1, '#D0F0FF', -14), (476.0, F17, 'capsules', 1.5, -1, '#E0FFFF', -8)):
    Dec(t({'type': 'piece', 'style': A3 + style, 'x': x, 'y': y, 'h': h, 'order': order, 'scale': flip, 'color': col}))
# lights and lab furniture in the tower heights, the archive and the intervention room
for x, y, style, h, flip, order in ((415.6, 56.4, 'lamp_violet', 1.6, 1, -8), (402.6, 56.4, 'capsule_tall', 1.5, -1, -8), (421.0, 51.0, 'window_lab', 3.0, 1, -16),
                                    (429.8, 62.4, 'capsules', 1.2, 1, -8), (418.6, 29.4, 'lamp_violet', 1.6, 1, -8), (459.6, F14, 'lamp_violet', 1.8, -1, -8),
                                    (458.4, F17, 'capsule_tall', 1.8, 1, -8), (473.6, F17, 'lamp_violet', 1.7, -1, -8), (470.0, 26.6, 'window_lab', 2.6, 1, -16),
                                    (449.4, F16, 'lamp_mushroom', 1.6, 1, -8)):
    Dec(t({'type': 'piece', 'style': A3 + style, 'x': x, 'y': y, 'h': h, 'order': order, 'scale': flip, 'color': '#FFFFFF'}))
for x, top, bottom in ((423.4, 33.0, 29.6), (425.6, 33.0, 29.6), (428.4, 33.0, 29.6), (430.6, 33.0, 29.6),
                       (419.4, 49.0, 43.8), (421.6, 49.0, 43.8), (420.4, 49.0, 47.8), (422.6, 49.0, 47.8), (414.4, 49.0, 41.8),
                       (416.6, 49.0, 41.8), (424.4, 49.0, 45.8), (426.6, 49.0, 45.8)):
    Dec(t({'type': 'cord', 'x': x, 'y': top, 'h': top - bottom + .25, 'w': .3, 'order': -7, 'speed': 1.0, 'color': '#8C78B8'}))
# hanging cords for the pit and junction platforms
for x, top, bottom in ((441.4, 33.0, 25.4), (442.6, 33.0, 25.4), (437.4, 33.0, 21.4), (438.6, 33.0, 21.4),
                       (452.4, 37.8, 23.8), (454.0, 37.8, 23.8), (449.4, 37.8, 25.8), (451.0, 37.8, 25.8)):
    Dec(t({'type': 'cord', 'x': x, 'y': top, 'h': top - bottom + .25, 'w': .28, 'order': -7, 'speed': 1.0, 'color': '#8C78B8'}))
# the focus of rupture (C16): a green infected heart in the wall; the intervention system (C17): cyan
Dec(t({'type': 'light', 'x': 474.0, 'y': 14.0, 'w': 5, 'scale': .8, 'color': '#A7DB69', 'speed': .9}))
for x, y, w, color, speed in ((426.0, 22.0, 14, '#63D3D6', .4), (442.0, 20.0, 12, '#8361B6', .45), (447.0, 42.4, 22, '#63D3D6', .35),
                              (422.0, 52.0, 18, '#8361B6', .4), (466.0, 24.6, 18, '#63D3D6', .45), (465.0, 14.6, 24, '#A7DB69', .35)):
    Dec(t({'type': 'light', 'x': x, 'y': y, 'w': w, 'scale': .8, 'color': color, 'speed': speed}))
for x, y, w, h, color in ((426, 24, 20, 10, '#C8F0FF'), (446, 26, 20, 22, '#D8D0FF'), (447, 43, 30, 5, '#C8F8FF'),
                          (422, 53, 20, 26, '#D8C8FF'), (464, 16, 32, 8, '#D8FFC8')):
    Dec(t({'type': 'motes', 'x': x, 'y': y, 'w': w, 'h': h, 'count': 16, 'color': color, 'order': -3}))

open(path, 'w', encoding='utf-8', newline='\n').write(json.dumps(d, indent=1, ensure_ascii=False))
print('act3 zone C authored:', len(rooms), 'rooms')
