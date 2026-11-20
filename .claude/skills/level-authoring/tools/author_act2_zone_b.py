"""Acto II — Bosque Respirante, zona B (Copas Alveolares: B01–B06) + Luma's lumen-flower errand (Acto I).
Idempotent: elements tagged "_src": "act2b" are removed before re-adding. Run after author_act2_zone_a.py.
Design: 09_docs/Acto_2/INNER_ABYSS_Acto_II_Guion_y_Diseno_Produccion.md §2 Zona B, §3 escenas 05–08, §4.3.
Layout (above the Raíces del Aliento): B01 trunk climbs from the top of the A03 current; its lower branch
leads east to B02 (double jump), its crown to B03 (optional air puzzle). B02 -> B04 needs the double jump,
B03 -> B05 too (a wall), so the Mirador always comes after the shared double jump. B04 climbs to the
B05 membrane bridge; B06 (secret) hangs above the bridge and only opens to a double jump. A lift wakes
from B02 and becomes the shortcut down to the Refugio del Suspiro (A04).
usage: python author_act2_zone_b.py <path to SC_Act1_Prototype.json>"""
import json, sys

path = sys.argv[1]
d = json.loads(open(path, encoding='utf-8').read())
g = d['geometry']
TAG = 'act2b'
DJ = 'ability.double_jump'


def strip(lst):
    return [x for x in (lst or []) if not (isinstance(x, dict) and x.get('_src') == TAG)]


def t(x):
    x['_src'] = TAG
    return x


for key in ('solids', 'platforms', 'movers', 'currents', 'decor', 'doors', 'killZones'):
    g[key] = strip(g.get(key))
g['cave']['carves'] = strip(g['cave']['carves'])
for key in ('rooms', 'links', 'entries', 'dialogues', 'objectives', 'enemies'):
    d[key] = strip(d.get(key))

# ------------------------------------------------------------------ rooms and links
rooms = [
    ('b01', 'Tronco de los Ecos', 131.8, 144.0, 12.5, 30.0),
    ('b02', 'Copas de la Marea Aérea', 144.0, 158.4, 12.5, 26.0),
    ('b03', 'Cámara de los Alvéolos Velados', 143.0, 157.0, 26.2, 34.0),
    ('b04', 'Mirador del Aliento', 158.4, 172.4, 16.0, 27.0),
    ('b05', 'Puente de Membranas', 156.4, 178.8, 27.0, 34.0),
    ('b06', 'Cámara del Eco Hueco', 168.6, 179.0, 34.2, 40.5),
]
for rid, name, x0, x1, y0, y1 in rooms:
    d['rooms'].append(t({'id': rid, 'name': name, 'area': 'roots', 'secret': rid == 'b06', 'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1}))
for a, b, kind, flag in (('a03', 'b01', 'vertical', None), ('b01', 'b02', 'path', None), ('b01', 'b03', 'vertical', None),
                         ('b02', 'a04', 'shortcut', 'act2.shortcut.b02'), ('b02', 'b04', 'path', None), ('b03', 'b05', 'path', None),
                         ('b04', 'b05', 'vertical', None), ('b05', 'b06', 'secret', None)):
    link = {'a': a, 'b': b, 'kind': kind}
    if flag: link['requiresFlag'] = flag
    d['links'].append(t(link))

# ------------------------------------------------------------------ ground, walls, ledges
S = g['solids'].append
S(t({'x0': 131.8, 'x1': 146.4, 'top': 14.3, 'bottom': 11.5}))      # B01 floor (west of the lift shaft)
S(t({'x0': 148.6, 'x1': 158.4, 'top': 14.3, 'bottom': 11.5}))      # B02 floor (east of the lift shaft)
S(t({'x0': 158.4, 'x1': 172.4, 'top': 18.6, 'bottom': 13.8}))      # B04 floor: a 4.3 u step from B02 -> needs the double jump
S(t({'x0': 143.0, 'x1': 157.0, 'top': 27.2, 'bottom': 26.4}))      # B03 floor (B02's ceiling)
S(t({'x0': 155.6, 'x1': 156.4, 'top': 31.6, 'bottom': 27.2}))      # B03 east wall: 4.4 u, only a double jump clears it
S(t({'x0': 168.8, 'x1': 170.8, 'top': 35.0, 'bottom': 34.2}))      # B06 floor, with an opening over the entry ledge
S(t({'x0': 174.8, 'x1': 179.0, 'top': 35.0, 'bottom': 34.2}))
P = g['platforms'].append
for x0, x1, top, kind in (
        (133.2, 136.2, 17.4, 'nodule'), (138.0, 141.0, 20.4, 'branch'), (133.6, 136.8, 23.4, 'membrane'), (139.0, 143.0, 26.2, 'branch'),  # B01
        (146.6, 149.6, 32.6, 'nodule'),                                                                                                  # B03 niche
        (161.0, 163.8, 21.6, 'nodule'), (165.5, 168.5, 24.4, 'branch'),                                                                 # B04 -> B05
        (157.0, 162.0, 27.2, 'membrane'), (163.0, 168.0, 27.2, 'membrane'), (169.0, 174.0, 27.2, 'membrane'), (175.0, 178.6, 27.2, 'membrane'),  # B05 bridge
        (171.2, 174.4, 31.6, 'nodule'), (170.8, 174.8, 35.0, 'membrane')):                                                           # B06 entry
    P(t({'x0': x0, 'x1': x1, 'top': top, 'kind': kind}))
# B02: an elastic bladder (breathing pulse) and the shortcut lift to the Refugio del Suspiro, woken from above
g['movers'].append(t({'id': 'act2.mover.canopy_bladder', 'x0': 151.2, 'y0': 14.4, 'x1': 151.2, 'y1': 16.0, 'w': 1.8, 'speed': 1.2, 'pause': 0.6}))
g['movers'].append(t({'id': 'act2.mover.refuge_lift', 'x0': 146.5, 'y0': -3.15, 'x1': 146.5, 'y1': 14.3, 'w': 2.0, 'speed': 3.0, 'pause': 1.6,
                      'requiresFlag': 'act2.shortcut.b02', 'leverX': 150.0, 'leverY': 14.3, 'label': 'Despertar la vejiga del atajo'}))
# B03: a small current lifting to the veiled alveoli niche (air puzzle)
g['currents'].append(t({'id': 'act2.current.veiled', 'x0': 150.4, 'x1': 152.2, 'y0': 27.2, 'y1': 32.4, 'lift': 5.2, 'descend': -1.4}))
# cavities
for x0, x1, y0, y1, rnd in ((131.8, 144.2, 12.6, 30.0, 2.0), (144.2, 158.4, 12.6, 26.0, 2.4), (146.2, 148.8, 8.0, 14.6, 0.6),
                            (143.0, 157.0, 26.6, 34.0, 2.2), (158.4, 172.4, 18.4, 30.0, 2.6), (156.4, 178.8, 26.8, 34.0, 2.0),
                            (168.6, 179.0, 34.2, 40.5, 2.4)):
    g['cave']['carves'].append(t({'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1, 'round': rnd}))

# ------------------------------------------------------------------ entries
E = d['entries'].append
E(t({'type': 'checkpoint', 'id': 'act2.cp.trunk', 'x': 134.4, 'y': 14.3}))
E(t({'type': 'checkpoint', 'id': 'act2.cp.mirador', 'x': 160.6, 'y': 18.6}))
E(t({'type': 'checkpoint', 'id': 'act2.cp.bridge', 'x': 158.4, 'y': 27.2}))
E(t({'type': 'mutagen', 'id': 'act2.mutagen.trunk', 'x': 141.5, 'y': 21.6, 'amount': 1}))
E(t({'type': 'mutagen', 'id': 'act2.mutagen.canopy', 'x': 156.4, 'y': 15.4, 'amount': 2}))
E(t({'type': 'mutagen', 'id': 'act2.mutagen.bridge', 'x': 177.0, 'y': 28.4, 'amount': 2}))
E(t({'type': 'memory', 'id': 'act2.memory.veiled', 'x': 148.1, 'y': 33.8}))
E(t({'type': 'node_health', 'id': 'act2.node.mirador', 'x': 169.4, 'y': 18.6}))
E(t({'type': 'capacity_energy', 'id': 'act2.capacity.echo', 'x': 177.0, 'y': 36.4}))
E(t({'type': 'memory_core', 'id': 'act2.core.forest', 'label': 'Bosque Respirante', 'x': 170.0, 'y': 35.0, 'amount': 2}))
E(t({'type': 'blocked', 'id': 'act2.block.c01', 'label': 'Linde Marchito', 'x': 178.4, 'y': 28.4}))

d['enemies'].append(t({'kind': 'parasite', 'x': 139.2, 'y': 23.0, 'zone': 2.6, 'health': 3}))
d['enemies'].append(t({'kind': 'fragment', 'x': 154.0, 'y': 14.3, 'health': 4, 'zone': 2.4, 'requiresFlag': DJ}))
d['enemies'].append(t({'kind': 'parasite', 'x': 170.4, 'y': 30.6, 'zone': 2.2, 'health': 3}))

# ------------------------------------------------------------------ scenes 05–08 (diálogo propuesto del guion)
L = lambda s, x: {'speaker': s, 'text': x}
D = d['dialogues'].append
D(t({'id': 'act2.dialogue.trunk', 'x': 133.6, 'y': 16.0, 'w': 1.6, 'h': 3.6, 'lines': [
    L('Kael', 'Podemos ascender por las copas o revisar el conducto lateral.'), L('Cero', 'Entonces no hay un único camino.'),
    L('Kael', 'Nunca lo hubo.')]}))
D(t({'id': 'act2.dialogue.double_pulse', 'x': 152.6, 'y': 16.4, 'w': 2.0, 'h': 4.0, 'grantFlag': DJ, 'autosave': True,
     'message': 'Doble salto desbloqueado para ambos: salta otra vez en el aire.', 'lines': [
    L('Cero', '¡Pensé que no llegaría!'), L('Kael', 'Lo hiciste. Tu cuerpo siguió el segundo pulso.'),
    L('Cero', '¿Podemos repetirlo?'), L('Kael', 'Creo que acabas de descubrir cómo.')]}))
D(t({'id': 'act2.mirador', 'sequence': 'reveal', 'x': 164.6, 'y': 20.4, 'w': 2.0, 'h': 3.6, 'focusX': 171.0, 'focusY': 25.0, 'zoom': 8.2, 'lines': [
    L('Cero', '¿Siempre has vivido aquí?'), L('Kael', 'He recorrido lugares muy distintos, pero siempre regresaba al mismo deber.'),
    L('Cero', '¿Nunca pensaste en explorar solo por curiosidad?'), L('Kael', 'No tenía un motivo.'), L('Cero', '¿Y ahora?'),
    L('Kael', 'Ahora tengo un compañero que no sabe quedarse quieto.'), L('Cero', '¿Eso es malo?'), L('Kael', 'Todavía estoy decidiéndolo.')]}))
D(t({'id': 'act2.mirador.luma', 'x': 168.4, 'y': 20.4, 'w': 2.0, 'h': 3.6, 'requiresFlag': 'act1.quest.luma_flower.done', 'lines': [
    L('Cero', 'Cuando volvamos a la aldea, le contaré a Luma todo lo que se ve desde aquí.'), L('Kael', 'Te hará cien preguntas.'),
    L('Cero', 'Entonces tendré que verlo todo dos veces.')]}))
D(t({'id': 'act2.dialogue.echo', 'x': 172.8, 'y': 36.6, 'w': 2.0, 'h': 3.2, 'lines': [
    L('Cero', 'Este lugar guarda el sonido.'), L('Kael', 'Quizá guardaba algo más.')]}))
d['objectives'].append(t({'id': 'act2.obj.canopy', 'text': 'Asciende a las Copas Alveolares', 'x': 152.6, 'y': 14.3,
                          'doneFlag': DJ, 'requires': 'act2.rest.first'}))

# ------------------------------------------------------------------ Luma's lumen flower (optional errand, Acto I)
E(t({'type': 'story', 'id': 'act1.quest.luma_flower', 'label': 'Flor lumen: Luma estará feliz de verla.', 'x': 11.6, 'y': 7.9,
     'style': 'act2/flora_leaf'}))
for e in d['entries']:
    if e.get('type') == 'npc' and e.get('id') == 'act1.npc.luma':
        ask = [L('Luma', 'En el Puente de Venas crece una flor lumen que nunca he podido alcanzar.'),
               L('Cero', 'Si la veo, te la traeré.'), L('Luma', '¿¡De verdad!?')]
        if not any(l.get('text') == ask[0]['text'] for l in e['lines']):
            e['lines'].extend(ask)
D(t({'id': 'act1.quest.luma_flower.done', 'x': 52.0, 'y': -1.5, 'w': 3.0, 'h': 4.0, 'requiresFlag': 'act1.quest.luma_flower', 'lines': [
    L('Luma', '¡La flor lumen! ¡Brilla todavía más que las mías!'), L('Cero', 'La encontré en el Puente de Venas, como dijiste.'),
    L('Luma', 'Entonces ya conoces el mejor lugar para ver el flujo. ¡Gracias, Cero!')]}))

# ------------------------------------------------------------------ dressing (kit = transitional art, background layers)
Dec = g['decor'].append
for x, y, h, par, order, style in ((138.0, 22.0, 10.0, .30, -60, 'tree_crystal_b'), (151.0, 20.0, 7.0, .36, -61, 'arch_bridge'),
                                   (165.0, 23.5, 9.0, .30, -62, 'arch_great'), (174.0, 34.0, 8.0, .34, -60, 'tree_crystal_a')):
    Dec(t({'type': 'landmark', 'style': 'act2/' + style, 'x': x, 'y': y, 'h': h, 'scale': par, 'order': order, 'color': '#A792C8C8'}))
for x, y, h, style, flip in ((136.4, 14.3, 1.0, 'flora_mushrooms_blue', 1), (143.4, 14.3, 1.2, 'flora_crystal', -1), (155.6, 14.3, 1.1, 'flora_coral', 1),
                             (163.0, 18.6, 1.3, 'flora_leaf', 1), (171.0, 18.6, 1.1, 'flora_mushroom_glow', -1), (145.0, 27.2, 0.9, 'flora_bulbs', 1),
                             (153.6, 27.2, 1.0, 'flora_sporeball', -1), (176.4, 35.0, 1.1, 'flora_crystal', 1)):
    Dec(t({'type': 'piece', 'style': 'act2/' + style, 'x': x, 'y': y, 'h': h, 'order': 3, 'scale': flip}))
for x, y, h, style in ((140.0, 27.4, 1.8, 'hang_membrane_d'), (152.0, 24.0, 1.6, 'hang_membrane_a'), (166.0, 28.4, 1.7, 'hang_membrane_b')):
    Dec(t({'type': 'piece', 'style': 'act2/' + style, 'x': x, 'y': y, 'h': h, 'order': -20, 'color': '#E8D4F0'}))
Dec(t({'type': 'piece', 'style': 'act2/pod_cave_c', 'x': 173.6, 'y': 34.6, 'h': 5.4, 'order': -28, 'color': '#B8A6D0'}))
for x, y, w, h, color in ((138, 21, 12, 16, '#B8FFF6'), (151, 19, 14, 12, '#FFD0E8'), (165, 23, 14, 10, '#B8FFF6'), (167, 30, 22, 7, '#FFE0F0'), (174, 37, 10, 6, '#C8F8FF')):
    Dec(t({'type': 'motes', 'x': x, 'y': y, 'w': w, 'h': h, 'count': 12, 'color': color, 'order': -3}))
for x, y, w, color in ((138, 20, 8, '#9EE8FF'), (151, 18, 8, '#FFB8DA'), (165, 22, 9, '#A0FFF0'), (174, 37, 6, '#E0C8FF')):
    Dec(t({'type': 'light', 'x': x, 'y': y, 'w': w, 'scale': 0.7, 'color': color, 'speed': 0.45}))

open(path, 'w', encoding='utf-8', newline='\n').write(json.dumps(d, indent=1, ensure_ascii=False))
print('zone B authored:', len(rooms), 'rooms')
