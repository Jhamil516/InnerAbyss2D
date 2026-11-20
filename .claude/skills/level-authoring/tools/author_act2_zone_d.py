"""Acto II — Bosque Respirante, zona D (Corazón de Esporas: D01–D04). Run after zones A, B and C.
Idempotent: elements tagged "_src": "act2d" are removed before re-adding.
Design: 09_docs/Acto_2/INNER_ABYSS_Acto_II_Guion_y_Diseno_Produccion.md §2 Zona D, §3 escenas 15–20, §7.
East of the Pulmón de las Sombras (C04) at the same floor: D01 sanctuary antechamber with the guardian's silhouette;
D02 Cámara del Polen (breathing platforms over a ridge, three pulsing hearts, pre-boss checkpoint); D03 Trono de la
Madre (Madre de las Esporas, two breathing platforms to reach the upper nodules, root door to the east opens on
victory); D04 Membrana de la Elección (Regenerar / Contener) and the conduit towards the Ciudad de Carne (Act III).
usage: python author_act2_zone_d.py <path to SC_Act1_Prototype.json>"""
import json, sys

path = sys.argv[1]
d = json.loads(open(path, encoding='utf-8').read())
g = d['geometry']
TAG = 'act2d'
F = 27.2                    # zone C / D floor
BOSS = 'act2.boss.spore_mother'
ARENA0, ARENA1, BOSSX = 259.0, 281.0, 270.0


def strip(lst):
    return [x for x in (lst or []) if not (isinstance(x, dict) and x.get('_src') == TAG)]


def t(x):
    x['_src'] = TAG
    return x


for key in ('solids', 'platforms', 'movers', 'currents', 'decor', 'doors', 'killZones', 'gates'):
    g[key] = strip(g.get(key))
g['cave']['carves'] = strip(g['cave']['carves'])
for key in ('areas', 'rooms', 'links', 'entries', 'dialogues', 'objectives', 'enemies'):
    d[key] = strip(d.get(key))
# zone C left a map marker where D01 would be: the antechamber now exists
d['entries'] = [e for e in d['entries'] if e.get('id') != 'act2.block.d01']

# ------------------------------------------------------------------ region
for a in d['areas']:
    if a['id'] == 'act2.area.withered':
        a['maxX'] = 229.4
d['areas'].append(t({'id': 'act2.area.spores', 'name': 'Corazón de Esporas', 'minX': 229.4, 'maxX': 330,
                     'color': '#D88AC0', 'rockTint': '#FFEAF4', 'terrain': 'act2', 'backdropMix': 0.85, 'tendrils': '#D890C0'}))
for s in d['sectors']:
    if s['id'] == 'act2.sector.forest':
        s['w'] = 222          # x 86 → 308

# ------------------------------------------------------------------ rooms and links
rooms = [
    ('d01', 'Antesala de las Raíces', 229.4, 244.0, 26.4, 33.0),
    ('d02', 'Cámara del Polen', 244.0, 258.6, 26.4, 33.6),
    ('d03', 'Trono de la Madre', 258.6, 281.6, 26.4, 37.6),
    ('d04', 'Membrana de la Elección', 281.6, 306.0, 26.4, 33.4),
]
for rid, name, x0, x1, y0, y1 in rooms:
    d['rooms'].append(t({'id': rid, 'name': name, 'area': 'roots', 'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1}))
for a, b, kind, flag in (('c04', 'd01', 'path', None), ('d01', 'd02', 'path', None), ('d02', 'd03', 'path', None),
                         ('d03', 'd04', 'path', BOSS)):
    link = {'a': a, 'b': b, 'kind': kind}
    if flag: link['requiresFlag'] = flag
    d['links'].append(t(link))

# ------------------------------------------------------------------ ground, ridge, breathing platforms, doors
S = g['solids'].append
S(t({'x0': 229.4, 'x1': 306.0, 'top': F, 'bottom': 24.6}))
P = g['platforms'].append
P(t({'x0': 249.4, 'x1': 252.8, 'top': F + 3.2, 'kind': 'membrane'}))     # D02 pollen ledge (reached with the breath)
S(t({'x0': 306.0, 'x1': 307.6, 'top': 33.0, 'bottom': 24.6}))             # end of the conduit (Act III beyond)
P(t({'x0': 253.4, 'x1': 255.4, 'top': F + 1.6, 'kind': 'nodule'}))       # step down after the ridge
M = g['movers'].append
M(t({'id': 'act2.mover.pollen_breath', 'x0': 247.6, 'y0': F + .4, 'x1': 247.6, 'y1': F + 3.4, 'w': 2.0, 'speed': 0.85, 'pause': 1.2}))
M(t({'id': 'act2.mover.throne_left', 'x0': 266.4, 'y0': F + 1.0, 'x1': 266.4, 'y1': F + 3.0, 'w': 2.0, 'speed': 0.8, 'pause': 1.1}))
M(t({'id': 'act2.mover.throne_right', 'x0': 273.6, 'y0': F + 3.0, 'x1': 273.6, 'y1': F + 1.0, 'w': 2.0, 'speed': 0.8, 'pause': 1.1}))
g['doors'].append(t({'id': 'act2.door.throne_roots', 'x': 281.9, 'y': F, 'w': 1.2, 'h': 4.6, 'flags': [BOSS],
                     'label': 'Las raíces de la Madre sellan el paso.',
                     'openMessage': 'Las raíces se relajan: se abre el camino hacia la Membrana de la Elección.'}))
g['doors'].append(t({'id': 'act2.door.flesh_conduit', 'x': 299.0, 'y': F, 'w': 1.2, 'h': 4.6, 'flags': ['act2.complete'],
                     'label': 'Tras esta membrana late el conducto hacia la Ciudad de Carne.',
                     'openMessage': 'El conducto hacia la Ciudad de Carne se abre.'}))
for x0, x1, y0, y1, rnd in ((229.2, 244.2, 26.8, 33.0, 2.0), (244.0, 258.8, 26.8, 33.6, 2.2), (258.6, 281.8, 26.8, 37.6, 2.6),
                            (281.6, 299.6, 26.8, 33.4, 2.0), (299.4, 306.2, 26.8, 31.6, 1.2)):
    g['cave']['carves'].append(t({'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1, 'round': rnd}))

# ------------------------------------------------------------------ entries
E = d['entries'].append
E(t({'type': 'sanctuary', 'id': 'act2.sanctuary.antechamber', 'label': 'Antesala de las Raíces', 'x': 237.4, 'y': F, 'style': 'act2/shrine_lotus'}))
E(t({'type': 'checkpoint', 'id': 'act2.cp.throne', 'x': 256.6, 'y': F}))            # pre-boss checkpoint (escena 16)
E(t({'type': 'node_health', 'id': 'act2.node.pollen', 'x': 245.6, 'y': F}))
E(t({'type': 'mutagen', 'id': 'act2.mutagen.ridge', 'x': 251.1, 'y': F + 4.3, 'amount': 2}))
E(t({'type': 'spore_mother', 'id': BOSS, 'label': 'Madre de las Esporas', 'x': BOSSX, 'y': F, 'x0': ARENA0, 'x1': ARENA1, 'amount': 5}))
E(t({'type': 'membrane_choice', 'id': 'act2.choice', 'x': 290.0, 'y': F}))
E(t({'type': 'checkpoint', 'id': 'act2.cp.choice', 'x': 283.6, 'y': F}))
E(t({'type': 'blocked', 'id': 'act2.block.act3', 'label': 'Ciudad de Carne', 'x': 306.0, 'y': 28.4}))

d['enemies'].append(t({'kind': 'parasite', 'x': 251.0, 'y': 31.6, 'zone': 2.2, 'health': 3}))
d['enemies'].append(t({'kind': 'fragment', 'x': 241.6, 'y': F, 'health': 5, 'zone': 2.0, 'variant': 'agile'}))

# ------------------------------------------------------------------ scenes 15–16 (diálogo del guion)
L = lambda s, x: {'speaker': s, 'text': x}
D = d['dialogues'].append
D(t({'id': 'act2.dialogue.antechamber', 'x': 233.0, 'y': 29.0, 'w': 1.6, 'h': 3.6, 'autosave': True, 'lines': [
    L('Cero', '¿Esa criatura está causando todo esto?'), L('Kael', 'O está intentando evitar que empeore.'),
    L('Cero', 'Entonces quizá podamos pasar sin hacerle daño.'), L('Kael', 'Ojalá.')]}))
# escena 16: taught by the three hearts, not by text; the flag records that the player saw them
D(t({'id': 'act2.boss_intro_seen', 'x': 254.2, 'y': 29.0, 'w': 1.6, 'h': 3.6, 'lines': []}))
D(t({'id': 'act2.act3_threshold', 'x': 303.4, 'y': 28.8, 'w': 1.6, 'h': 3.4, 'requiresFlag': 'act2.complete', 'lines': [],
     'message': 'CIUDAD DE CARNE — ACTO III. (En desarrollo: el viaje continúa en la próxima versión.)'}))
d['objectives'].append(t({'id': 'act2.obj.mother', 'text': 'Llega al Trono de la Madre', 'x': ARENA0, 'y': F,
                          'doneFlag': BOSS, 'requires': 'act2.synchrony_solved'}))
d['objectives'].append(t({'id': 'act2.obj.choice', 'text': 'Decide el destino de la membrana', 'x': 290.0, 'y': F,
                          'doneFlag': 'act2.complete', 'requires': BOSS}))

# ------------------------------------------------------------------ dressing: the heart of spores
Dec = g['decor'].append
# D01: the guardian's silhouette behind the membranes (escena 15), far plane
Dec(t({'type': 'piece', 'style': 'act2/boss/mother_body', 'x': 242.0, 'y': F + .4, 'h': 5.2, 'order': -40, 'scale': 1, 'color': '#3C2440A8'}))
for x, y, h, par, order, style, col in ((236.0, 30.6, 8.0, .30, -60, 'arch_great', '#B48CB0C0'), (262.0, 32.0, 10.0, .26, -62, 'tree_crystal_a', '#C090B8B0'),
                                        (290.0, 30.4, 8.0, .30, -61, 'arch_bridge', '#A888B8C0')):
    Dec(t({'type': 'landmark', 'style': 'act2/' + style, 'x': x, 'y': y, 'h': h, 'scale': par, 'order': order, 'color': col}))
# D02: the three hearts of the nest (three distinct pulses), embedded above the ridge
for x, y, style, col in ((249.0, 31.6, 'boss/mother_nodule_a', '#B8FFF6'), (251.1, 32.2, 'boss/mother_nodule_b', '#C8FFF8'), (253.2, 31.6, 'boss/mother_nodule_c', '#B8FFF6')):
    Dec(t({'type': 'piece', 'style': 'act2/' + style, 'x': x, 'y': y, 'h': .8, 'order': -6, 'scale': 1, 'color': col}))
for x, y, w, speed in ((249.0, 32.0, 2.4, .7), (251.1, 32.6, 2.6, 1.0), (253.2, 32.0, 2.4, 1.35)):
    Dec(t({'type': 'light', 'x': x, 'y': y, 'w': w, 'scale': .8, 'color': '#63DCD8', 'speed': speed}))
# throne roots and spore pods around the arena
for x, y, h, style, flip, col in ((260.4, F, 1.4, 'boss/mother_pod_a', 1, '#FFD8F0'), (279.6, F, 1.2, 'boss/mother_pod_c', -1, '#FFD8F0'),
                                  (232.0, F, 1.0, 'flora_bulbs', 1, '#F0C8E8'), (242.4, F, 1.4, 'flora_sporeball', -1, '#FFB8E0'),
                                  (246.0, F, 1.0, 'flora_mushroom', 1, '#F8C8E8'), (284.6, F, 1.2, 'flora_leaf', 1, '#E8D8F0'),
                                  (296.0, F, 1.1, 'flora_coral', -1, '#E8C8E0')):
    Dec(t({'type': 'piece', 'style': 'act2/' + style, 'x': x, 'y': y, 'h': h, 'order': 3, 'scale': flip, 'color': col}))
for x, y, h, style in ((240.0, 32.2, 1.6, 'hang_membrane_a'), (257.0, 32.6, 1.5, 'hang_membrane_c'), (303.0, 30.8, 1.4, 'hang_membrane_a')):
    Dec(t({'type': 'piece', 'style': 'act2/' + style, 'x': x, 'y': y, 'h': h, 'order': -20, 'color': '#E8C0E0'}))
for x, y, w, h, color in ((236, 29.5, 13, 5, '#FFD0F0'), (251, 30.0, 13, 5, '#FFC8E8'), (270, 31.5, 22, 8, '#FFC0E8'), (292, 29.5, 16, 5, '#E8D0FF')):
    Dec(t({'type': 'motes', 'x': x, 'y': y, 'w': w, 'h': h, 'count': 14, 'color': color, 'order': -3}))
# D04 contraluces: green (Cero) and cyan (Kael), never good/bad symbolism
for x, y, w, color, speed in ((237.4, 29.5, 6, '#F0A0E0', .5), (270.0, 33.0, 14, '#FF9AD8', .4), (287.2, 29.4, 5, '#7CF08C', .45), (292.8, 29.4, 5, '#63DCD8', .45)):
    Dec(t({'type': 'light', 'x': x, 'y': y, 'w': w, 'scale': .8, 'color': color, 'speed': speed}))

open(path, 'w', encoding='utf-8', newline='\n').write(json.dumps(d, indent=1, ensure_ascii=False))
print('zone D authored:', len(rooms), 'rooms')
