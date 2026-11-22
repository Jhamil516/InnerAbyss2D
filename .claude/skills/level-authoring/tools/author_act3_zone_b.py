"""Acto III — Ciudad de Carne, increment 2: Distritos Orgánicos (C07–C11). Run after author_act3_zone_a.py.
Idempotent: elements tagged "_src": "act3b" are removed before re-adding.
Design: 09_docs/acto_3/INNER_ABYSS_Acto_III_Guion_Mapa_Claude.md §2 (rooms, graph), §5 escenas 04, 06, 07, 08, §6 (E31–E33).
  C07 Barrio de los Portadores floor 21.6 (x 360–394) — under the plaza; porters, the first sick citizen (escena 04)
  C08 Mercado de Nódulos      floor 29.4 (x 374–394) — the merchant (escena 06); a porters' lift down to C07
  C09 Viviendas Suspendidas   37.8 → 49.8 (x 373–410) — housing pods on tissue bridges; the sealed lab above (escena 07)
  C10 Canal del Pulso         floor 15.6 (x 309–372) — the canal under the city: acid pools, pulsing membranes;
                              openings to C05 and C07, a hatch to C03 (shortcut opened from the canal)
  C11 Enfermería Celular      floor 29.4 (x 394–414) — the healer and the sick (escena 08, varies with the Act II choice)
Loops: C06↔C07↔C08 (lift), C05↔C10↔C07, C10↔C03 (hatch), C04↔C09↔C08.
usage: python author_act3_zone_b.py <path to SC_Act1_Prototype.json>"""
import json, sys

path = sys.argv[1]
d = json.loads(open(path, encoding='utf-8').read())
g = d['geometry']
TAG = 'act3b'
F7, F8, F10, F9, F11 = 21.6, 29.4, 15.6, 37.8, 29.4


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
for s in d['sectors']:
    if s['id'] == 'act3.sector.city':
        s['x'], s['y'], s['w'], s['h'] = 306, 10, 110, 51

# ------------------------------------------------------------------ rooms and links
rooms = [
    ('a3c07', 'C07 · Barrio de los Portadores', 360.0, 394.0, 21.0, 27.8),
    ('a3c08', 'C08 · Mercado de Nódulos', 374.0, 394.0, 28.8, 37.6),
    ('a3c09', 'C09 · Viviendas Suspendidas', 373.0, 410.0, 37.6, 58.0),
    ('a3c10', 'C10 · Canal del Pulso', 309.0, 372.0, 15.0, 20.4),
    ('a3c11', 'C11 · Enfermería Celular', 394.0, 414.0, 28.8, 36.8),
]
for rid, name, x0, x1, y0, y1 in rooms:
    d['rooms'].append(t({'id': rid, 'name': name, 'area': 'city', 'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1}))
for a, b, kind, flag in (('a3c06', 'a3c07', 'vertical', None), ('a3c07', 'a3c08', 'vertical', None), ('a3c06', 'a3c08', 'path', None),
                         ('a3c08', 'a3c11', 'path', None), ('a3c04', 'a3c09', 'path', None), ('a3c08', 'a3c09', 'vertical', None),
                         ('a3c05', 'a3c10', 'vertical', None), ('a3c07', 'a3c10', 'vertical', None),
                         ('a3c03', 'a3c10', 'shortcut', 'act3.valve.canal')):
    link = {'a': a, 'b': b, 'kind': kind}
    if flag: link['requiresFlag'] = flag
    d['links'].append(t(link))

# ------------------------------------------------------------------ tissue
S = lambda x0, x1, top, bottom: g['solids'].append(t({'x0': x0, 'x1': x1, 'top': top, 'bottom': bottom}))
P = lambda x0, x1, top, kind: g['platforms'].append(t({'x0': x0, 'x1': x1, 'top': top, 'kind': kind}))
S(306.0, 372.0, F10, 11.6)         # C10: canal bed
S(306.0, 309.0, F7, F10)           # C10: west wall under C05
S(372.0, 394.0, F7, 11.6)          # C07 floor and the east end of the canal
S(374.0, 378.0, F8, 27.8)          # C08 floor, west of the porters' lift
S(380.4, 394.0, F8, 27.8)          # C08 floor, east of the lift
S(394.0, 416.0, F11, 11.6)         # C11 floor (and the east wall of C07)
S(394.0, 412.0, F9, 36.8)          # C09 housing floor = vault of the clinic
S(410.0, 412.0, 60.0, F9)          # C09 east wall
S(371.0, 373.0, 60.0, 44.6)        # C09 west wall above the walkway vault
S(373.0, 412.0, 60.0, 58.6)        # C09 upper vault
S(414.0, 416.0, 36.8, F11)         # C11 east wall (C12 lies beyond: next increment)
# C06 → C07 drop: ledges to climb back
P(372.6, 374.4, 23.6, 'nodule')
P(370.4, 372.2, 25.6, 'membrane')
# C10 climbs: under C05 (318.8–320.8), under the C03 hatch (342.9–345.1), up to C07 (362–364.4)
for x0, x1, top in ((320.9, 322.9, 17.6), (318.9, 320.7, 19.6), (345.4, 347.4, 17.2), (343.0, 345.0, 19.0),
                    (364.8, 366.8, 17.6), (362.2, 364.2, 19.6)):
    P(x0, x1, top, 'nodule' if top < 19 else 'membrane')
# C08 → C09 climb (market balconies) and the C09 housing climb
for x0, x1, top, kind in ((386.0, 388.2, 31.4, 'nodule'), (383.0, 385.4, 33.4, 'membrane'), (380.4, 382.6, 35.6, 'nodule'),
                          (373.2, 376.8, 38.0, 'membrane'), (377.6, 381.2, 38.2, 'membrane'), (383.0, 386.0, 39.8, 'nodule'),
                          (387.4, 390.2, 41.8, 'membrane'), (384.0, 386.4, 43.8, 'nodule'), (379.6, 382.6, 45.8, 'membrane'),
                          (384.2, 387.2, 47.8, 'membrane'), (397.0, 399.4, 39.8, 'nodule'), (400.6, 403.0, 41.8, 'membrane'),
                          (398.4, 400.8, 43.8, 'nodule')):
    P(x0, x1, top, kind)
S(388.0, 397.0, 49.8, 48.8)        # C09 top balcony (escena 07): the sealed lab is far above it
S(401.6, 410.0, 46.0, 45.0)        # C09 upper housing terrace (reached from the right-hand climb)
P(397.6, 400.4, 47.8, 'membrane')  # terrace ↔ balcony
S(394.0, 401.0, 56.4, 55.4)        # the sealed laboratory ledge (triple jump: 6.6 above the balcony)
g['movers'].append(t({'id': 'act3.mover.porter_lift', 'x0': 378.2, 'y0': 22.0, 'x1': 378.2, 'y1': F8, 'w': 2.0, 'speed': 1.2, 'pause': 1.5}))
# C10: acid pools crossed on pulsing membranes (timed), a fixed nodule between them
g['acid'].append(t({'x0': 326.0, 'x1': 334.0, 'y': F10}))
g['acid'].append(t({'x0': 350.0, 'x1': 358.0, 'y': F10}))
for x0, x1, phase in ((326.4, 329.6, 0.0), (330.6, 333.6, 1.0), (350.4, 353.6, 0.4), (354.6, 357.6, 1.4)):
    g['pulses'].append(t({'x0': x0, 'x1': x1, 'top': 17.0, 'on': 2.6, 'off': 1.2, 'phase': phase}))
# the canal hatch into C03 (opened from below)
g['doors'].append(t({'id': 'act3.door.canal_hatch', 'x': 344.0, 'y': F7, 'w': 2.2, 'horizontal': True, 'flags': ['act3.valve.canal'],
                     'label': 'Una escotilla del canal. Se acciona desde abajo.',
                     'openMessage': 'La escotilla se abre: el canal conecta con el Ascensor Arterial.'}))
g['valves'].append(t({'id': 'act3.valve.canal', 'x': 348.2, 'y': F10, 'label': 'Abrir la escotilla del canal',
                      'message': 'El canal empuja la escotilla hacia arriba: atajo al Ascensor Arterial.'}))
for x0, x1, y0, y1, rnd in ((309.0, 372.2, 16.0, 20.4, 1.0), (360.0, 394.2, 22.0, 27.8, 1.4), (374.0, 394.2, 29.8, 37.6, 1.8),
                            (373.0, 410.2, 38.0, 58.4, 2.6), (394.0, 414.2, 29.8, 36.8, 1.8)):
    g['cave']['carves'].append(t({'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1, 'round': rnd}))

# ------------------------------------------------------------------ entries
E = d['entries'].append
L = lambda s, x: {'speaker': s, 'text': x}
E(t({'type': 'checkpoint', 'id': 'act3.cp.porters', 'x': 366.6, 'y': F7}))
E(t({'type': 'checkpoint', 'id': 'act3.cp.canal', 'x': 314.0, 'y': F10}))
E(t({'type': 'checkpoint', 'id': 'act3.cp.housing', 'x': 405.6, 'y': 46.0}))
E(t({'type': 'checkpoint', 'id': 'act3.cp.clinic', 'x': 396.2, 'y': F11}))
E(t({'type': 'node_energy', 'id': 'act3.node.canal', 'x': 341.0, 'y': F10}))
E(t({'type': 'mutagen', 'id': 'act3.mutagen.balcony', 'x': 392.6, 'y': 50.4, 'amount': 2}))
E(t({'type': 'mutagen', 'id': 'act3.mutagen.canal', 'x': 330.0, 'y': 18.6, 'amount': 1}))
E(t({'type': 'blocked', 'id': 'act3.block.c12', 'label': 'C12 · Descenso Sellado', 'x': 413.0, 'y': 30.4}))
E(t({'type': 'blocked', 'id': 'act3.block.c15', 'label': 'C15 · Torre de la División (laboratorio sellado)', 'x': 397.6, 'y': 57.0}))
# C07: porters at work and a family with a weakened member (escena 04)
E(t({'type': 'npc', 'id': 'act3.npc.porter_c', 'label': 'Portador del Barrio', 'x': 368.0, 'y': F7, 'color': '#FFE4D8', 'style': 'Citizen', 'h': .95,
     'x0': 363.0, 'x1': 376.0, 'lines': [L('Portador del Barrio', 'Bajamos nutrientes al barrio y subimos lo que sobra. Siempre fue así.'),
                                          L('Cero', '¿Y ahora?'), L('Portador del Barrio', 'Ahora sobra menos. Y pesa más.')], 'repeat': 'Abran paso, por favor.'}))
E(t({'type': 'npc', 'id': 'act3.npc.family_parent', 'label': 'Habitante', 'x': 385.0, 'y': F7, 'color': '#FFD8E4', 'style': 'Citizen', 'h': 1.05,
     'lines': [L('Habitante', 'Ayer podía caminar; hoy apenas percibe el flujo.')], 'repeat': 'No se aparta de mi lado. Yo tampoco del suyo.'}))
E(t({'type': 'npc', 'id': 'act3.npc.family_sick', 'label': 'Habitante debilitado', 'x': 387.0, 'y': F7, 'color': '#B8C0B0', 'style': 'Citizen', 'h': .8,
     'lines': [L('Habitante debilitado', '... el flujo... suena lejos...')], 'repeat': '...'}))
# C08: the merchant (escena 06)
E(t({'type': 'npc', 'id': 'act3.npc.merchant', 'label': 'Mercader de Nódulos', 'x': 386.6, 'y': F8, 'color': '#FFE8B8', 'style': 'Citizen', 'h': 1.15,
     'lines': [L('Mercader de Nódulos', 'Esa forma de ponerte delante de él... te enseñaron en las aldeas del flujo, ¿verdad?'),
               L('Kael', 'Me enseñó la Aldea del Flujo, sí.'),
               L('Mercader de Nódulos', 'Allí aún se cuidan unos a otros. Aquí cada uno cuida su nódulo.'),
               L('Cero', '¿Y quién cuida la ciudad?'), L('Mercader de Nódulos', 'Los registros, dicen. Yo nunca los he visto.')],
     'repeat': 'Nódulos frescos, recién latidos.'}))
# C11: the healer and the sick (escena 08)
E(t({'type': 'npc', 'id': 'act3.npc.healer', 'label': 'Sanadora', 'x': 404.0, 'y': F11, 'color': '#FFD0E8', 'style': 'Healer', 'h': 1.6,
     'lines': [L('Sanadora', 'Los traen cansados. Los curo. Vuelven a caminar... y unos días después vuelven a caer.')],
     'repeat': 'Lo que parece sanar a veces se rompe por dentro.'}))
for i, (x, name) in enumerate(((399.4, 'Paciente'), (408.6, 'Paciente dormido'))):
    E(t({'type': 'npc', 'id': 'act3.npc.patient_%d' % i, 'label': name, 'x': x, 'y': F11, 'color': '#C8CCB8', 'style': 'Citizen', 'h': .8,
         'lines': [L(name, '... tengo frío por dentro.' if i == 0 else '...')], 'repeat': '...'}))

# ------------------------------------------------------------------ enemies (E31 urban fragment, E32 immune patroller, E33 tissue blade)
N = d['enemies'].append
N(t({'kind': 'fragment', 'profile': 'a3_fragment', 'x': 366.0, 'y': F10, 'health': 4, 'zone': 2.2}))        # C10 east
N(t({'kind': 'fragment', 'profile': 'a3_fragment', 'x': 322.0, 'y': F10, 'health': 4, 'zone': 2.0}))        # C10 west
N(t({'kind': 'immune', 'profile': 'a3_patroller', 'x': 340.0, 'y': F10, 'health': 7, 'zone': 2.4}))        # C10 middle (flank it)
N(t({'kind': 'fragment', 'profile': 'a3_blade', 'variant': 'agile', 'x': 404.0, 'y': F9, 'health': 5, 'zone': 2.6}))   # C09 housing floor
N(t({'kind': 'fragment', 'profile': 'a3_fragment', 'x': 392.0, 'y': F7, 'health': 4, 'zone': 1.6}))        # C07 east (away from the family)

# ------------------------------------------------------------------ scenes 04, 06 (variant), 07, 08 (+ Act II variants)
D = d['dialogues'].append
D(t({'id': 'A3_FirstSickCitizenSeen', 'x': 382.6, 'y': 23.2, 'w': 1.6, 'h': 3.4, 'autosave': True, 'lines': [
    L('Habitante', 'Ayer podía caminar; hoy apenas percibe el flujo.'), L('Cero', '¿Nadie puede curarlo?'),
    L('Kael', 'No conocemos la causa.'), L('Cero', 'Entonces deberíamos encontrarla.')]}))
D(t({'id': 'act3.dialogue.market_luma', 'x': 384.0, 'y': 31.0, 'w': 1.6, 'h': 3.4, 'requiresFlag': 'act1.quest.luma_flower.done', 'lines': [
    L('Mercader de Nódulos', 'Llevas polen de flor de aldea en el filo. Alguien allí te quiere bien.'),
    L('Cero', 'Una niña llamada Luma.'), L('Mercader de Nódulos', 'Entonces no la hagas esperar demasiado.')]}))
D(t({'id': 'act3.dialogue.housing_lab', 'x': 391.0, 'y': 51.0, 'w': 1.6, 'h': 3.4, 'lines': [
    L('Cero', 'Algún día alcanzaremos esa cámara.'), L('Kael', 'Cuando sepamos cómo subir sin caer.')]}))
D(t({'id': 'A3_ClinicVisited', 'x': 400.8, 'y': 31.0, 'w': 1.6, 'h': 3.4, 'autosave': True, 'lines': [
    L('Sanadora', 'Lo que parece sanar... a veces se rompe por dentro.'), L('Cero', 'Yo vi algo parecido en el bosque.'),
    L('Kael', 'Por eso debemos comprenderlo antes de intervenir.')]}))
D(t({'id': 'act3.dialogue.clinic_regenerated', 'x': 405.6, 'y': 31.0, 'w': 1.6, 'h': 3.4, 'requiresFlag': 'act2.choice.regenerate', 'lines': [
    L('Kael', 'Ya vimos qué ocurrió cuando intentamos repararlo a ciegas.'),
    L('Cero', 'Brilló verde... y pensé que era vida.')]}))
D(t({'id': 'act3.dialogue.clinic_contained', 'x': 405.6, 'y': 31.0, 'w': 1.6, 'h': 3.4, 'requiresFlag': 'act2.choice.contain', 'lines': [
    L('Cero', 'Contuvimos el daño... pero no salvamos lo que estaba sufriendo.'),
    L('Kael', 'Estable no es lo mismo que sano.')]}))
d['objectives'].append(t({'id': 'act3.obj.clinic', 'text': 'Visita la Enfermería Celular', 'x': 400.8, 'y': F11,
                          'doneFlag': 'A3_ClinicVisited', 'requires': 'A3_CityHubVisited'}))

# ------------------------------------------------------------------ dressing
Dec = g['decor'].append
A3 = 'act3/'
Dec(t({'type': 'landmark', 'style': A3 + 'far_city', 'x': 395.0, 'y': 44.0, 'h': 14.0, 'scale': .18, 'order': -72, 'color': '#D0A0B8A8'}))
# C07: porters' quarter (warm lamps, sacks of nutrients)
for x, style, h, flip, col in ((362.0, 'lamp_mushroom', 2.0, 1, '#FFE8E0'), (378.0, 'capsules', 1.5, -1, '#FFF0F0'), (390.6, 'lamp_mushroom', 1.9, -1, '#FFE8E0')):
    Dec(t({'type': 'piece', 'style': A3 + style, 'x': x, 'y': F7, 'h': h, 'order': -6, 'scale': flip, 'color': col}))
for x in (370.0, 381.0):
    Dec(t({'type': 'sac', 'x': x, 'y': 26.4, 'h': 1.2, 'order': -12, 'speed': 1.0}))
# C08: the market stalls
for x, style, h, flip, col in ((376.2, 'lamp_violet', 2.0, 1, '#FFFFFF'), (382.0, 'capsules', 1.7, 1, '#FFF8E8'), (389.8, 'crystal_cluster', 1.2, -1, '#F0FFFF'),
                               (392.8, 'lamp_mushroom', 2.2, -1, '#FFF0E0')):
    Dec(t({'type': 'piece', 'style': A3 + style, 'x': x, 'y': F8, 'h': h, 'order': -6, 'scale': flip, 'color': col}))
Dec(t({'type': 'piece', 'style': A3 + 'arch_small', 'x': 386.8, 'y': F8, 'h': 2.6, 'order': -20, 'scale': 1, 'color': '#D89CAC'}))
# C09: housing pods on tissue bridges, the sealed lab window far above
for x, y, h, flip in ((380.0, 46.0, 1.8, 1), (392.0, 49.8, 2.1, -1), (406.0, 46.0, 1.9, 1), (399.0, F9, 1.7, -1)):
    Dec(t({'type': 'piece', 'style': 'home_pod', 'x': x, 'y': y, 'h': h, 'order': -10, 'scale': flip, 'color': '#F8D0DC'}))
Dec(t({'type': 'piece', 'style': A3 + 'window_lab', 'x': 397.6, 'y': 56.4, 'h': 2.8, 'order': -8, 'scale': 1, 'color': '#D0F8FF'}))
Dec(t({'type': 'piece', 'style': A3 + 'bridge_flesh', 'x': 405.0, 'y': 50.6, 'h': 1.4, 'order': -34, 'scale': -1, 'color': '#B88098'}))
for x, top, bottom in ((384.4, 49.0, 39.8), (385.8, 49.0, 39.8), (388.0, 49.0, 41.8), (389.8, 49.0, 41.8), (384.4, 49.0, 43.8),
                       (380.0, 52.0, 45.8), (382.2, 52.0, 45.8), (384.6, 52.0, 47.8), (386.8, 52.0, 47.8), (398.0, 52.0, 47.8), (400.0, 52.0, 47.8),
                       (397.4, 43.6, 39.8), (399.0, 43.6, 39.8), (401.0, 45.0, 41.8), (402.6, 45.0, 41.8), (398.8, 47.6, 43.8), (400.4, 47.6, 43.8),
                       (383.4, 36.8, 33.4), (385.0, 36.8, 33.4), (380.8, 36.8, 35.6), (386.4, 36.8, 31.4), (387.8, 36.8, 31.4)):
    Dec(t({'type': 'cord', 'x': x, 'y': top, 'h': top - bottom + .25, 'w': .3, 'order': -7, 'speed': 1.0, 'color': '#C87890'}))
# C09: lamps among the homes so the climb reads in the dark
for x, y, style, h, flip in ((395.4, 49.8, 'lamp_mushroom', 1.7, -1), (408.4, 46.0, 'capsules', 1.4, 1), (378.4, 38.2, 'lamp_violet', 1.5, 1),
                             (388.6, 41.8, 'lamp_violet', 1.3, -1), (404.0, 37.8, 'lamp_mushroom', 1.6, 1)):
    Dec(t({'type': 'piece', 'style': A3 + style, 'x': x, 'y': y, 'h': h, 'order': -8, 'scale': flip, 'color': '#FFFFFF'}))
# C10: the canal (cold surgical light, drips over the pools)
for x in (330.0, 354.0):
    Dec(t({'type': 'drips', 'x': x, 'y': 18.4, 'w': 8, 'h': 4, 'count': 8, 'color': '#A7DB69', 'order': -2}))
Dec(t({'type': 'piece', 'style': A3 + 'crystal_cluster', 'x': 312.6, 'y': F10, 'h': 1.1, 'order': -4, 'scale': 1, 'color': '#E0FFFF'}))
Dec(t({'type': 'piece', 'style': A3 + 'capsule_tall', 'x': 346.6, 'y': F10, 'h': 1.6, 'order': -6, 'scale': -1, 'color': '#E0FFFF'}))
# C11: the clinic beds (tall capsules) and a soft light
for x in (399.4, 408.6, 411.6):
    Dec(t({'type': 'piece', 'style': A3 + 'capsule_tall', 'x': x, 'y': F11, 'h': 2.0, 'order': -9, 'scale': 1, 'color': '#D8FFF8'}))
Dec(t({'type': 'piece', 'style': A3 + 'crystal_cluster', 'x': 396.0, 'y': F11, 'h': 1.0, 'order': -4, 'scale': -1, 'color': '#F0FFFF'}))
for x, y, w, color, speed in ((372.0, 24.4, 12, '#E8B98C', .4), (384.0, 32.2, 10, '#E8B98C', .35), (392.0, 51.0, 8, '#8361B6', .45),
                              (397.6, 56.8, 3, '#63D3D6', .6), (340.0, 18.0, 30, '#63D3D6', .5), (404.0, 32.2, 10, '#63D3D6', .4),
                              (387.0, 43.0, 12, '#F6A0B0', .4)):
    Dec(t({'type': 'light', 'x': x, 'y': y, 'w': w, 'scale': .8, 'color': color, 'speed': speed}))
for x, y, w, h, color in ((377, 24.5, 30, 5, '#FFE0C8'), (384, 33, 18, 6, '#FFE8C8'), (391, 47, 34, 16, '#FFC8D8'), (340, 18, 60, 4, '#C8FFF0'),
                          (404, 32.5, 18, 6, '#D8FFF8')):
    Dec(t({'type': 'motes', 'x': x, 'y': y, 'w': w, 'h': h, 'count': 16, 'color': color, 'order': -3}))

open(path, 'w', encoding='utf-8', newline='\n').write(json.dumps(d, indent=1, ensure_ascii=False))
print('act3 zone B authored:', len(rooms), 'rooms')
