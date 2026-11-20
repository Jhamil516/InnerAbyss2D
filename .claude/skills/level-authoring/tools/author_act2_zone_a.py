"""Acto II — Bosque Respirante, zona A (Raíces del Aliento: A01–A04), appended to SC_Act1_Prototype.json.
Idempotent: every element it writes is tagged and removed before re-adding, so re-running re-authors zone A.
Design source: 09_docs/Acto_2/INNER_ABYSS_Acto_II_Guion_y_Diseno_Produccion.md (§2 Zona A, §3 escenas 01–04).
usage: python author_act2_zone_a.py <path to SC_Act1_Prototype.json>"""
import json, sys

path = sys.argv[1]
d = json.loads(open(path, encoding='utf-8').read())
g = d['geometry']
TAG = 'act2a'          # every authored element carries "_src": "act2a" (JsonUtility ignores unknown fields)
FLOOR = -3.15
BOSS = 'act1.boss.crimson_sentinel'


def strip(lst):
    return [x for x in (lst or []) if not (isinstance(x, dict) and x.get('_src') == TAG)]


def t(x):
    x['_src'] = TAG
    return x


for key in ('solids', 'platforms', 'movers', 'currents', 'decor', 'doors', 'killZones'):
    g[key] = strip(g.get(key))
g['cave']['carves'] = strip(g['cave']['carves'])
for key in ('areas', 'sectors', 'rooms', 'links', 'entries', 'dialogues', 'objectives', 'enemies'):
    d[key] = strip(d.get(key))

# ------------------------------------------------------------------ the Act I arena opens east
# the original scene ended with an invisible «Right boundary» wall at x = 90 (0.6 x 44 u): the Bosque
# Respirante continues past it, so its collider is disabled (the carved cave encloses the new region)
if 'Right boundary' not in g.setdefault('disable', []):
    g['disable'].append('Right boundary')
for s in g['solids']:
    if s['x0'] == 85.9 and s['x1'] == 87.1:
        s['bottom'] = 0.95          # the right wall now stands above a 4.1 u passage sealed by a door
g['doors'].append(t({'id': 'act2.door.breath_threshold', 'x': 86.5, 'y': FLOOR, 'w': 1.3, 'h': 4.1, 'flags': [BOSS],
                     'label': 'Más allá de la barrera algo respira. El Centinela aún custodia el paso.',
                     'openMessage': 'La barrera se abre: el aire del Bosque Respirante entra en el Mar Carmesí.'}))

# ------------------------------------------------------------------ region
for a in d['areas']:
    if a['id'] == 'act1.area.barrier':
        a['maxX'] = 87
d['areas'].append(t({'id': 'act2.area.roots', 'name': 'Bosque Respirante', 'minX': 87, 'maxX': 300,
                     'color': '#8C86E0', 'rockTint': '#F4EEFF', 'terrain': 'act2', 'backdropMix': 0.85, 'tendrils': '#A88AD8'}))
d['sectors'].append(t({'id': 'act2.sector.forest', 'name': 'Bosque Respirante', 'coreId': 'act2.core.forest',
                       'x': 86, 'y': -12, 'w': 100, 'h': 56}))

# ------------------------------------------------------------------ rooms (map) and links
rooms = [
    ('a01', 'Umbral del Primer Aliento', 87.1, 106, -4, 10),
    ('a02', 'Jardín Bronquial', 106, 124.5, -7, 8),
    ('a03', 'Nido de Corrientes', 124.5, 132, -4, 17.5),
    ('a04', 'Refugio del Suspiro', 132, 150, -4, 8.5),
]
for rid, name, x0, x1, y0, y1 in rooms:
    d['rooms'].append(t({'id': rid, 'name': name, 'area': 'roots', 'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1}))
for a, b, kind in (('arena', 'a01', 'path'), ('a01', 'a02', 'path'), ('a02', 'a03', 'path'), ('a03', 'a04', 'path')):
    d['links'].append(t({'a': a, 'b': b, 'kind': kind}))

# ------------------------------------------------------------------ ground, ledges, cavities
for x0, x1, top, bottom in ((86.4, 114, FLOOR, -8), (114, 118, -5.6, -8), (118, 150, FLOOR, -8), (150, 151.4, 14, -8)):
    g['solids'].append(t({'x0': x0, 'x1': x1, 'top': top, 'bottom': bottom}))
for x0, x1, top, kind in (
        (92.0, 95.4, 0.7, 'membrane'), (97.6, 101.0, 3.5, 'branch'), (102.0, 104.8, 6.3, 'nodule'),   # A01 climb to a secret
        (111.6, 115.6, 3.7, 'membrane'), (117.0, 120.6, 5.3, 'branch'),                              # A02 garden canopy
        (121.4, 124.2, 11.9, 'nodule'), (128.9, 131.8, 14.3, 'branch'),                              # A03 top of the current
        (136.0, 140.4, 3.4, 'branch')):                                                              # A04 mirador (east end keeps the shortcut lift shaft clear)
    g['platforms'].append(t({'x0': x0, 'x1': x1, 'top': top, 'kind': kind}))
# A02: a bladder that rises and falls with the breath (escena 02), from the floor to the canopy
g['movers'].append(t({'id': 'act2.mover.breath_bladder', 'x0': 108.6, 'y0': -1.2, 'x1': 108.6, 'y1': 2.9,
                      'w': 2.2, 'speed': 0.9, 'pause': 1.3}))
# A03: the ascending current (escena 03)
g['currents'].append(t({'id': 'act2.current.nest', 'x0': 125.8, 'x1': 128.6, 'y0': -3.1, 'y1': 15.6,
                        'lift': 6.8, 'descend': -1.6}))
for x0, x1, y0, y1, rnd in ((87.4, 105.6, -3.3, 9.6, 3.0), (105.6, 124.4, -6.0, 7.9, 2.6), (124.4, 132.2, -3.3, 17.4, 1.8),
                            (132.2, 150.0, -3.3, 8.4, 2.6)):
    g['cave']['carves'].append(t({'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1, 'round': rnd}))
g['killZones'].append(t({'x0': 86, 'x1': 160, 'y': -20}))

# ------------------------------------------------------------------ entries
E = d['entries'].append
E(t({'type': 'checkpoint', 'id': 'act2.cp.threshold', 'x': 90.0, 'y': FLOOR}))
E(t({'type': 'checkpoint', 'id': 'act2.cp.nest', 'x': 124.9, 'y': FLOOR}))
E(t({'type': 'sanctuary', 'id': 'act2.sanctuary.breath', 'label': 'Refugio del Suspiro', 'x': 141.0, 'y': FLOOR, 'style': 'act2/shrine_lotus'}))
E(t({'type': 'mutagen', 'id': 'act2.mutagen.threshold', 'x': 103.4, 'y': 7.4, 'amount': 2}))
E(t({'type': 'mutagen', 'id': 'act2.mutagen.garden', 'x': 118.8, 'y': 6.4, 'amount': 1}))
E(t({'type': 'mutagen', 'id': 'act2.mutagen.nest', 'x': 122.8, 'y': 13.0, 'amount': 2}))
E(t({'type': 'memory', 'id': 'act2.memory.mirador', 'x': 138.2, 'y': 4.6}))
E(t({'type': 'node_health', 'id': 'act2.node.garden', 'x': 116.0, 'y': -5.0}))
E(t({'type': 'blocked', 'id': 'act2.block.c02', 'label': 'Velo Esmeralda (Infiltración)', 'x': 116.0, 'y': -5.6}))
E(t({'type': 'blocked', 'id': 'act2.block.b01', 'label': 'Tronco de los Ecos', 'x': 131.4, 'y': 15.4}))

# ------------------------------------------------------------------ light encounters (escena 03: «encuentros ligeros»)
d['enemies'].append(t({'kind': 'fragment', 'x': 121.5, 'y': FLOOR, 'health': 4, 'zone': 2.4}))
d['enemies'].append(t({'kind': 'parasite', 'x': 130.2, 'y': 8.6, 'zone': 2.2, 'health': 3}))

# ------------------------------------------------------------------ scenes 01–04 (GDD Acto II §3, diálogo propuesto)
L = lambda s, x: {'speaker': s, 'text': x}
d['dialogues'].append(t({'id': 'act2.entered', 'sequence': 'reveal', 'x': 90.6, 'y': -1.5, 'w': 2.0, 'h': 5.0,
                         'focusX': 99.0, 'focusY': 4.6, 'zoom': 7.6, 'requiresFlag': BOSS, 'lines': [
    L('Kael', 'Después del Mar Carmesí viene el Bosque Respirante. Escucha.'), L('Cero', '¿El viento?'),
    L('Kael', 'El aliento. Aquí cada rama respira con el organismo.'), L('Cero', 'Entonces el bosque está vivo de otra manera.'),
    L('Kael', 'Y también puede enfermar.')]}))
d['dialogues'].append(t({'id': 'act2.dialogue.breathing', 'x': 107.6, 'y': -1.5, 'w': 2.0, 'h': 5.0, 'lines': [
    L('Cero', '¡Está subiendo! ¿Siempre se mueve?'), L('Kael', 'Sigue el ritmo. No pelees contra él.'),
    L('Cero', 'Fácil decirlo cuando ya sabes cómo respira.'), L('Kael', 'Entonces aprendamos su ritmo juntos.')]}))
d['dialogues'].append(t({'id': 'act2.dialogue.current', 'x': 125.0, 'y': -1.5, 'w': 1.4, 'h': 5.0, 'lines': [
    L('Cero', '¿Y si el aire nos lleva demasiado alto?'), L('Kael', 'Mantén la calma. La corriente también te dejará bajar.')]}))
d['dialogues'].append(t({'id': 'act2.rest.first', 'x': 139.4, 'y': -1.5, 'w': 2.0, 'h': 5.0, 'lines': [
    L('Cero', 'Parece que todo este mundo tiene un lugar para descansar.'), L('Kael', 'Incluso los guardianes necesitan hacerlo.'),
    L('Cero', 'No parece que tú descanses mucho.'), L('Kael', 'Desde que te conocí, menos.'),
    L('Cero', 'Eso fue un cumplido, ¿verdad?'), L('Kael', 'Todavía no estoy seguro.')]}))
d['objectives'].append(t({'id': 'act2.obj.roots', 'text': 'Explora las Raíces del Aliento', 'x': 141.0, 'y': FLOOR,
                          'doneFlag': 'act2.rest.first', 'requires': BOSS}))

# ------------------------------------------------------------------ dressing: lung-forest pieces (kit = transitional art)
D = g['decor'].append
for x, y, h, par, order, style in ((95.5, 3.6, 10.0, .32, -60, 'tree_crystal_a'), (113.5, 5.0, 6.4, .38, -61, 'arch_bridge_big'),
                                   (128.5, 8.5, 9.0, .30, -62, 'arch_great'), (144.5, 4.6, 10.0, .32, -60, 'tree_crystal_b')):
    D(t({'type': 'landmark', 'style': 'act2/' + style, 'x': x, 'y': y, 'h': h, 'scale': par, 'order': order, 'color': '#A792C8C8'}))
for x, y, h, style, flip in ((89.4, FLOOR, 1.3, 'flora_crystal', 1), (99.2, FLOOR, 1.4, 'flora_leaf', 1), (104.6, FLOOR, 1.1, 'flora_mushroom_glow', 1),
                             (110.6, FLOOR, 0.9, 'flora_mushrooms_blue', 1), (119.6, FLOOR, 1.0, 'flora_coral', 1), (123.0, FLOOR, 0.9, 'flora_bulbs', -1),
                             (133.6, FLOOR, 1.0, 'flora_sporeball', 1), (137.2, FLOOR, 1.2, 'flora_leaf', -1), (144.8, FLOOR, 1.2, 'flora_mushroom', 1)):
    D(t({'type': 'piece', 'style': 'act2/' + style, 'x': x, 'y': y, 'h': h, 'order': 3, 'scale': flip}))
for x, y, h, style in ((95.0, 7.4, 1.8, 'hang_membrane_a'), (115.0, 5.6, 1.6, 'hang_membrane_c'), (140.4, 6.6, 1.7, 'hang_membrane_b')):
    D(t({'type': 'piece', 'style': 'act2/' + style, 'x': x, 'y': y, 'h': h, 'order': -20, 'color': '#E8D4F0'}))
for x, style in ((124.9, 'column_a'), (131.7, 'column_b')):
    D(t({'type': 'piece', 'style': 'act2/' + style, 'x': x, 'y': FLOOR - .2, 'h': 13.0, 'order': -30, 'color': '#9C86B8'}))
D(t({'type': 'piece', 'style': 'act2/pod_cave_b', 'x': 141.0, 'y': -3.4, 'h': 5.2, 'order': -28, 'color': '#B8A6D0'}))
for x, y, w, h, color in ((96, 2, 18, 9, '#B8FFF6'), (115, 1, 18, 9, '#FFD0E8'), (128, 7, 6, 18, '#B8FFF6'), (141, 1, 18, 8, '#FFE0F0')):
    D(t({'type': 'motes', 'x': x, 'y': y, 'w': w, 'h': h, 'count': 12, 'color': color, 'order': -3}))
for x, y, w, color in ((96, 2.5, 9, '#9EE8FF'), (115, 1.5, 8, '#FFB8DA'), (128, 6, 5, '#A0FFF0'), (141, 0.5, 7, '#FFD8F0')):
    D(t({'type': 'light', 'x': x, 'y': y, 'w': w, 'scale': 0.7, 'color': color, 'speed': 0.45}))

open(path, 'w', encoding='utf-8', newline='\n').write(json.dumps(d, indent=1, ensure_ascii=False))
print('zone A authored:', len(rooms), 'rooms')
