"""Acto IV — Santuario del Pulso, increment 3: the injection and the decision D2 (IV07–IV08). Run after author_act4_common.py.
Idempotent: elements tagged "_src": "act4b" are removed before re-adding.
Design: 09_docs/Acto_4/INNER_ABYSS_Acto_IV_Guion_Completo.md §3.1, escenas IV-09…IV-13, §12 (D2, snapshot, Tab lock).
  IV07 Atrio de la Inyección  floor 37.8 (x 804–828) — the record of the humans' containment injection (IV-09, auto),
                              Kael administers it (IV-10, KaelInjected, irreversible), the argument (IV-11). The membrane
                              into IV08 opens only once the injection exists, so the D2 snapshot always includes it.
  IV08 Dos Umbrales           floor 37.8 (x 828–852) — a free sanctuary, the protected pre-decision snapshot on entry, IV-12;
                              two labelled thresholds, each with an explicit confirmation (never by walking past):
                              Kael's below (the containment passage, 37.8–42), Cero's on the upper ledge (45.8).
  C01 / K01                   the first metres of each route behind a membrane that only that route opens (next increments).
usage: python author_act4_choice.py <path to SC_Act1_Prototype.json>"""
import json, sys

path = sys.argv[1]
d = json.loads(open(path, encoding='utf-8').read())
g = d['geometry']
TAG = 'act4b'
F = 37.8
UP = 45.8           # Cero's ledge


def strip(lst):
    return [x for x in (lst or []) if not (isinstance(x, dict) and x.get('_src') == TAG)]


def t(x):
    x['_src'] = TAG
    return x


for key in ('solids', 'platforms', 'movers', 'decor', 'doors', 'gates', 'valves', 'killZones', 'acid', 'pulses'):
    g[key] = strip(g.get(key))
g['cave']['carves'] = strip(g['cave']['carves'])
for key in ('areas', 'sectors', 'rooms', 'links', 'entries', 'dialogues', 'objectives', 'enemies'):
    d[key] = strip(d.get(key))

# ------------------------------------------------------------------ open the Torre de Sincronía towards IV07
before = len(g['solids'])
g['solids'] = [s for s in g['solids'] if not (s.get('_src') == 'act4a' and abs(s['x0'] - 802) < .01 and abs(s['x1'] - 804) < .01
                                              and abs(s['top'] - 62) < .01 and abs(s['bottom'] - 33.8) < .01)]
assert len(g['solids']) in (before, before - 1)
d['entries'] = [e for e in d['entries'] if e.get('id') != 'act4.block.iv07']
for s in d['sectors']:
    if s['id'] == 'act4.sector.sanctuary': s['w'] = max(s['w'], 220)

# ------------------------------------------------------------------ rooms and links
rooms = [
    ('a4iv07', 'IV07 · Atrio de la Inyección', 802.0, 828.0, 37.2, 54.0),
    ('a4iv08', 'IV08 · Dos Umbrales', 828.0, 852.0, 37.2, 56.0),
    ('a4c01', 'C01 · Conducto de Infiltración', 852.0, 868.0, 45.2, 52.0),
    ('a4k01', 'K01 · Cámara de Contención', 852.0, 868.0, 37.2, 42.0),
]
for rid, name, x0, x1, y0, y1 in rooms:
    d['rooms'].append(t({'id': rid, 'name': name, 'area': 'sanctuary', 'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1}))
for a, b, kind, flag in (('a4iv06', 'a4iv07', 'path', 'act4.gate.last_sync'), ('a4iv07', 'a4iv08', 'path', 'KaelInjected'),
                         ('a4iv08', 'a4c01', 'path', 'FinalRouteCero'), ('a4iv08', 'a4k01', 'path', 'FinalRouteKael')):
    link = {'a': a, 'b': b, 'kind': kind}
    if flag: link['requiresFlag'] = flag
    d['links'].append(t(link))

# ------------------------------------------------------------------ tissue
S = lambda x0, x1, top, bottom: g['solids'].append(t({'x0': x0, 'x1': x1, 'top': top, 'bottom': bottom}))


def P(x0, x1, top, art=None, kind='nodule', art_top=None, art_scale=None):
    p = {'x0': x0, 'x1': x1, 'top': top, 'kind': kind}
    if art:
        p['art'] = 'act4/' + art
        if art_top is not None: p['artTop'] = art_top
        if art_scale is not None: p['artScale'] = art_scale
    g['platforms'].append(t(p))


# IV07: the atrium of the grafts — a low vault, the human record on the far wall
S(802.0, 804.0, 64.0, 54.0)          # closes IV06's high vault down to the atrium
S(804.0, 828.0, F, 33.8)
S(802.0, 830.0, 56.0, 54.0)
S(827.4, 828.6, 54.0, 42.8)          # above the membrane into IV08
g['doors'].append(t({'id': 'act4.door.atrium', 'x': 828.0, 'y': F, 'w': 1.2, 'h': 5.0, 'flags': ['KaelInjected'],
                     'label': 'La membrana del atrio no se abre todavía.', 'openMessage': 'La membrana se abre: los Dos Umbrales.'}))
# IV08: the two thresholds — a climb of single jumps to Cero's ledge, Kael's passage below it
S(828.0, 852.0, F, 33.8)
S(828.0, 854.0, 58.0, 56.0)
for x0, x1, top, art in ((836.0, 839.0, 39.8, 'pad_a'), (839.6, 842.6, 41.8, 'pad_c'), (836.4, 839.4, 43.8, 'pad_b')):
    P(x0, x1, top, art, art_top=.06)
S(841.0, 852.0, UP, 45.0)            # Cero's ledge (also the roof of Kael's passage)
# the membranes of each route: a wall between them, each door opened only by its own route
S(852.0, 853.2, 56.0, 50.6)          # above Cero's membrane
g['doors'].append(t({'id': 'act4.door.route_cero', 'x': 852.6, 'y': UP, 'w': 1.2, 'h': 4.8, 'flags': ['FinalRouteCero', 'FinalSeparationDone'],
                     'label': 'Una membrana estrecha reconoce el pulso de Cero.', 'openMessage': 'La membrana reconoce a Cero.'}))
g['doors'].append(t({'id': 'act4.door.route_kael', 'x': 852.6, 'y': F, 'w': 1.2, 'h': 4.2, 'flags': ['FinalRouteKael', 'FinalSeparationDone'],
                     'label': 'Una membrana de contención, rígida como una costra.', 'openMessage': 'La membrana de contención cede ante Kael.'}))
# C01 / K01: the first metres of each route (the routes themselves are the next increments)
S(852.0, 868.0, UP, 42.0)            # C01 floor / K01 roof (runs under Cero's membrane: no gap at the threshold)
S(852.0, 868.0, F, 33.8)             # K01 floor (runs under Kael's membrane)
S(853.2, 868.0, 52.0, 50.0)          # C01 roof
S(866.0, 868.0, 50.0, 45.8)
S(866.0, 868.0, 42.0, 37.8)
for x0, x1, y0, y1, rnd in ((800.0, 804.2, 38.0, 42.6, .4), (804.0, 828.2, 38.0, 54.0, 2.0), (828.0, 852.2, 38.0, 56.0, 2.2),
                            (853.0, 866.2, 46.0, 50.0, .6), (853.0, 866.2, 38.0, 42.0, .5)):
    g['cave']['carves'].append(t({'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1, 'round': rnd}))

# ------------------------------------------------------------------ entries
E = d['entries'].append
L = lambda s, x: {'speaker': s, 'text': x}
E(t({'type': 'checkpoint', 'id': 'act4.cp.atrium', 'x': 806.0, 'y': F}))
E(t({'type': 'sanctuary', 'id': 'act4.sanctuary.thresholds', 'label': 'Dos Umbrales', 'x': 832.0, 'y': F, 'style': 'shrine_petals'}))
# IV-12: the protected pre-decision snapshot, the moment the room is reached (before any confirmation)
E(t({'type': 'final_snapshot', 'id': 'act4.snapshot.d2', 'x0': 829.0, 'x1': 834.0, 'y': F}))
# IV-10: the injection (after the record, IV-09). The "#" line marks the surge.
E(t({'type': 'injection_scene', 'id': 'act4.scene.injection', 'x0': 815.0, 'x1': 826.0, 'y': F, 'tx': 819.0, 'ty': F, 'lines': [
    L('Kael', 'Ah...'), {'speaker': '#', 'text': 'surge'}, L('Cero', '¡Kael!'), L('Kael', 'Estoy... bien.'),
    L('Cero', 'Eso no parece estar bien.'), L('Kael', 'Todavía puedo decidir.')]}))
# IV-13: the two thresholds and their separations (mirror composition: each one keeps his own sword)
E(t({'type': 'final_threshold', 'id': 'act4.threshold.cero', 'style': 'cero', 'label': 'el camino de Cero', 'x': 849.6, 'y': UP,
     'tx': 851.0, 'ty': F, 'lines': [
    L('Cero', 'Kael... aún podemos hablar.'), L('Kael', 'Si sigo escuchándote, quizá ya no pueda hacer lo necesario.')]}))
E(t({'type': 'final_threshold', 'id': 'act4.threshold.kael', 'style': 'kael', 'label': 'el camino de Kael', 'x': 849.6, 'y': F,
     'tx': 838.0, 'ty': F, 'lines': [
    L('Cero', 'Kael... aún podemos hablar.'), L('Kael', 'Si sigo escuchándote, quizá ya no pueda hacer lo necesario.')]}))
E(t({'type': 'blocked', 'id': 'act4.block.c01', 'label': 'C01 · Conducto de Infiltración', 'x': 865.0, 'y': UP + .8}))
E(t({'type': 'blocked', 'id': 'act4.block.k01', 'label': 'K01 · Cámara de Contención', 'x': 865.0, 'y': F + .8}))

# ------------------------------------------------------------------ scenes IV-09, IV-11, IV-12
D = d['dialogues'].append
D(t({'id': 'KaelInjectionDiscovered', 'sequence': 'reveal', 'x': 811.5, 'y': 42.0, 'w': 1.8, 'h': 8.0, 'requiresFlag': 'act4.gate.last_sync', 'autosave': True,
     'focusX': 814.0, 'focusY': 41.5, 'zoom': 6.4, 'lines': [
    L('Kael', 'Este compuesto puede detener lo que se está extendiendo.'), L('Cero', 'Dice que no sabemos qué le hará al portador.'),
    L('Kael', 'Dice que aún hay una posibilidad.'), L('Cero', 'Kael... no quiero que te pierdas por mi culpa.'),
    L('Kael', 'No lo hago por culpa de nadie. Lo hago para protegerlos.')]}))
D(t({'id': 'A4_CannotSaveSameWay', 'x': 826.0, 'y': 42.0, 'w': 1.6, 'h': 8.0, 'requiresFlag': 'KaelInjected', 'lines': [
    L('Kael', 'Si no detenemos la infección, ya no quedará nadie.'),
    L('Cero', 'Si solo la detenemos, también condenamos lo que aún puede cambiar.'),
    L('Kael', 'Eso mismo dijiste antes de la enfermería.'), L('Cero', '...Lo sé.'),
    L('Kael', 'No puedo permitir que se repita.'), L('Cero', 'Y yo no puedo aceptar que la única respuesta sea destruirme.')]}))
D(t({'id': 'A4_TwoThresholdsSeen', 'x': 835.0, 'y': 42.0, 'w': 1.6, 'h': 8.0, 'requiresFlag': 'KaelInjected', 'lines': [
    L('Cero', '¿Y si hay otro camino?'), L('Kael', 'Lo hemos buscado juntos. Hasta aquí llegamos.'),
    L('Cero', 'No quiero perderte.'), L('Kael', 'Tampoco yo.')]}))
d['objectives'].append(t({'id': 'act4.obj.choice', 'text': 'Elegid un umbral', 'x': 849.6, 'y': F,
                          'doneFlag': 'FinalChoiceCommitted', 'requires': 'KaelInjected'}))

# ------------------------------------------------------------------ dressing
Dec = g['decor'].append
V = 'act4/'


def piece(style, x, y, h, flip=1, order=-8, color='#FFFFFF', rot=0.0):
    Dec(t({'type': 'piece', 'style': style if '/' in style else V + style, 'x': x, 'y': y, 'h': h, 'order': order, 'scale': flip,
           'color': color, 'rot': rot}))


def light(x, y, w, color, speed=.35, scale=.8):
    Dec(t({'type': 'light', 'x': x, 'y': y, 'w': w, 'scale': scale, 'color': color, 'speed': speed}))


for style, x, y, h, par in (('bg_6', 815.0, 46.0, 15.0, .45), ('bg_2', 840.0, 47.0, 17.0, .5)):
    Dec(t({'type': 'landmark', 'style': V + style, 'x': x, 'y': y, 'h': h, 'scale': par, 'order': -80, 'color': '#A8909CB0'}))
# IV07: human technology grafted into the tissue — a lab window (the record), capsules (the vial), cold cyan light
piece('act3/window_lab', 814.0, 40.5, 3.4, 1, -12, '#C8E8F0')
piece('act3/capsule_tall', 817.6, F, 2.2, 1, -9, '#B8E0E8')
piece('act3/capsules', 810.0, F, 1.6, -1, -9, '#B0C8D0')
piece('wall_column_b', 805.4, F, 8.0, 1, -12)
piece('vessel_b', 822.0, 52.0, 1.4, -1, -10)
piece('drip_b', 808.0, 54.0 - 2.6, 2.6, 1, -10)
# IV08: two thresholds facing each other — a green arch above (Cero), a cyan one below (Kael); no side looks "right"
piece('arch_vein_c', 849.6, UP, 5.0, 1, -12, '#D8F8D8')
piece('arch_small', 849.6, F, 4.0, -1, -12, '#D0F0F4')
piece('heart_cluster', 840.0, 56.0 - 2.6, 2.6, 1, -10, '#E8C0CC')
piece('fronds_b', 830.5, F, .9, 1, -4)
piece('glow_sprouts', 844.0, UP, .7, -1, -4)
for x, y, w, color, speed in ((814.0, 41.0, 10, '#64DDD7', .25), (817.6, 39.4, 3, '#C64C93', .7), (820.0, 47.0, 18, '#D87893', .3),
                              (832.0, 39.5, 5, '#FFF0B8', .5), (849.6, 48.0, 6, '#8AEA64', .45), (849.6, 40.0, 6, '#64DDD7', .45),
                              (840.0, 50.0, 20, '#D87893', .3)):
    light(x, y, w, color, speed)
for x, y, w, h, color in ((815, 45, 22, 9, '#C8FFF0'), (840, 47, 22, 16, '#FFE8F0')):
    Dec(t({'type': 'motes', 'x': x, 'y': y, 'w': w, 'h': h, 'count': 16, 'color': color, 'order': -3}))

open(path, 'w', encoding='utf-8', newline='\n').write(json.dumps(d, indent=1, ensure_ascii=False))
print('act4 injection + choice authored:', len(rooms), 'rooms')
