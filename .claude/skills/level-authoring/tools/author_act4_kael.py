"""Acto IV — Santuario del Pulso, increment 5: the route of Kael «El ciclo continúa» (K01–K06). Run after author_act4_cero.py.
Idempotent: elements tagged "_src": "act4k" are removed before re-adding.
Design: 09_docs/Acto_4/INNER_ABYSS_Acto_IV_Guion_Completo.md §3.3, escenas IV-K01…IV-K06 (the duel IV-K07 is increment 6).
Kael's world lies below Cero's (y < 34 east of K01, rising back to 37.8 at K06). Kael has no triple jump: every mandatory
step is a double jump at most (≤ 3.84 u); his own tools open the way — barrier/parry, Corte purificador, Impacto.
  K01 Cámara de Contención  floor 37.8 (x 852–868) — the first containment membrane that exhales pressure (barrier opens it,
                            a parry opens it longer; IV-K01); a shaft drops into the pulse
  K02 Columnas del Pulso    21.8 → 29.0 (x 854–904) — the climb around a radial column under a membrane that exhales along
                            the top ledge (telegraphed damage, IV-K02)
  K03 Fosa de los Mandatos  floor 9.8 (x 856–908) — optional: the record of the injection (IV-K03), Mutágeno, the shaft back up
  K04 Anillo de Presión     floor 29.0 (x 904–927) — K02 and K03 converge; a crust the Corte purificador clears, an anchor the
                            Impacto wakes — and a column rises to the conduit above (IV-K04)
  K05 Derrumbe Cian         x 927–982 — the chase: a cyan collapse behind, membranes that only Kael's guard opens, pieces of
                            floor that give way; intermediate checkpoint before the first membrane (IV-K05)
  K06 Último Respiro        floor 37.8 (x 982–1004) — checkpoint, free sanctuary, the trembling sword (IV-K06); B01 next
usage: python author_act4_kael.py <path to SC_Act1_Prototype.json>"""
import json, sys

path = sys.argv[1]
d = json.loads(open(path, encoding='utf-8').read())
g = d['geometry']
TAG = 'act4k'
F = 37.8
CHASE = 'act4.chase.cyan'
WAVE_HINT = 'La membrana exhala presión. Protégete de frente (K) cuando llegue la onda: retrocede y se abre. Un parry la abre más tiempo.'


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

# ------------------------------------------------------------------ replace the K01 stub of increment 3
near = lambda a, b: abs(a - b) < .01
g['solids'] = [s for s in g['solids'] if not (s.get('_src') == 'act4b' and (
    (near(s['x0'], 852) and near(s['x1'], 868) and near(s['top'], F) and near(s['bottom'], 33.8)) or
    (near(s['x0'], 866) and near(s['x1'], 868) and near(s['top'], 42) and near(s['bottom'], F))))]
d['entries'] = [e for e in d['entries'] if e.get('id') != 'act4.block.k01']
d['rooms'] = [r for r in d['rooms'] if r.get('id') != 'a4k01']
for s in d['sectors']:
    if s['id'] == 'act4.sector.sanctuary':
        top = s['y'] + s['h']
        s['y'] = min(s['y'], 4)
        s['h'] = top - s['y']

# ------------------------------------------------------------------ rooms and links
rooms = [
    ('a4k01', 'K01 · Cámara de Contención', 852.0, 868.0, 37.2, 42.0),
    ('a4k02', 'K02 · Columnas del Pulso', 854.0, 904.0, 21.2, 33.8),
    ('a4k03', 'K03 · Fosa de los Mandatos', 854.0, 910.0, 9.2, 21.8),
    ('a4k04', 'K04 · Anillo de Presión', 904.0, 927.5, 26.4, 40.4),
    ('a4k05', 'K05 · Derrumbe Cian', 926.0, 982.0, 22.0, 40.4),
    ('a4k06', 'K06 · Último Respiro', 982.0, 1004.0, 37.2, 46.0),
]
for rid, name, x0, x1, y0, y1 in rooms:
    d['rooms'].append(t({'id': rid, 'name': name, 'area': 'sanctuary', 'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1}))
for a, b, kind, flag in (('a4k01', 'a4k02', 'vertical', None), ('a4k02', 'a4k03', 'vertical', None), ('a4k02', 'a4k04', 'path', None),
                         ('a4k03', 'a4k04', 'vertical', None), ('a4k04', 'a4k05', 'vertical', 'act4.k04.anchor'),
                         ('a4k05', 'a4k06', 'path', CHASE)):
    link = {'a': a, 'b': b, 'kind': kind}
    if flag: link['requiresFlag'] = flag
    d['links'].append(t(link))

# ------------------------------------------------------------------ tissue
S = lambda x0, x1, top, bottom: g['solids'].append(t({'x0': x0, 'x1': x1, 'top': top, 'bottom': bottom}))


def P(x0, x1, top, art=None, kind='nodule', art_top=.06):
    p = {'x0': x0, 'x1': x1, 'top': top, 'kind': kind}
    if art:
        p['art'] = 'act4/' + art
        p['artTop'] = art_top
    g['platforms'].append(t(p))


# K01: the containment chamber (its roof and the membrane door come from increment 3); a shaft in its floor
S(852.0, 862.6, F, 33.8)
S(866.8, 868.0, F, 33.8)
S(866.8, 868.0, 42.0, F)             # east wall of the chamber
# K02: the junction under K01 and the climb around the radial column
S(854.0, 856.0, 33.8, 5.8)           # west wall of the junction and of the pit
S(856.0, 868.0, 21.8, 17.8)          # junction floor (a hole at 868–872 drops into K03)
S(872.0, 881.0, 21.8, 17.8)
P(875.6, 878.6, 25.4, 'pad_c')       # +3.6
S(881.0, 904.0, 29.0, 17.8)          # the radial column and the ledge to K04 (+3.6)
# K03: the pit of mandates (optional) and the shaft back up into K04
S(856.0, 908.0, 9.8, 5.8)
S(908.0, 910.0, 29.0, 5.8)
for i, top in enumerate((13.64, 17.48, 21.32, 25.16)):
    x0 = 904.2 if i % 2 == 0 else 905.6
    P(x0, x0 + 2.4, top, 'pad_a' if i % 2 == 0 else 'pad_b')
P(904.0, 908.0, 29.0, kind='membrane')   # the top of the shaft is part of the K04 floor
# K04: the ring of pressure — crust (Corte purificador), anchor (Impacto) and the column it wakes
S(908.0, 924.4, 29.0, 25.0)
S(906.0, 927.5, 42.0, 40.4)          # roof under Cero's world
g['gates'].append(t({'id': 'act4.k04.crust', 'kind': 'cyst', 'x': 912.6, 'y': 29.0, 'h': 11.4, 'w': 1.0}))
g['gates'].append(t({'id': 'act4.k04.anchor', 'kind': 'anchor', 'x': 919.6, 'y': 29.0, 'h': 1.2, 'w': .8}))
g['movers'].append(t({'id': 'act4.k04.column', 'x0': 924.5, 'y0': 29.0, 'x1': 924.5, 'y1': 35.8, 'w': 2.4, 'speed': 2.2, 'pause': 1.6,
                      'requiresFlag': 'act4.k04.anchor', 'noLever': True, 'label': 'La columna de presión'}))
S(924.4, 926.9, 27.0, 25.0)          # a shallow pit under the column (never a fall out of the world)
S(926.9, 938.0, 35.8, 25.0)          # the conduit above: start of the chase (a +6.8 step only the column reaches)
# K05: the cyan collapse — two membranes that exhale against him, pieces that give way, a low floor (a fall costs time)
S(926.0, 982.0, 42.0, 40.4)
S(936.0, 982.0, 25.8, 22.0)
S(947.2, 956.0, 33.8, 30.0)          # the intermediate checkpoint and the first membrane
S(965.0, 975.0, 36.6, 33.0)          # the second membrane
# K06: the last breath
S(980.5, 1004.0, F, 34.0)
S(1004.0, 1006.0, 46.0, F)           # B01 is the duel (increment 6)
for x0, x1, y0, y1, rnd in ((862.6, 866.8, 22.0, 38.0, .3), (856.0, 881.2, 22.0, 33.8, 1.2), (881.0, 904.2, 29.2, 33.8, .8),
                            (868.0, 872.0, 17.8, 22.0, .3), (856.0, 904.2, 10.0, 17.8, 1.2), (904.0, 908.0, 10.0, 29.2, .4),
                            (906.0, 927.6, 29.2, 40.4, 1.5), (926.0, 982.2, 26.0, 40.4, 1.5), (980.0, 1004.2, 38.0, 46.0, 1.2)):
    g['cave']['carves'].append(t({'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1, 'round': rnd}))

# ------------------------------------------------------------------ entries
E = d['entries'].append
L = lambda s, x: {'speaker': s, 'text': x}
E(t({'type': 'checkpoint', 'id': 'act4.cp.k02', 'x': 858.0, 'y': 21.8}))
E(t({'type': 'checkpoint', 'id': 'act4.cp.k05_start', 'x': 929.6, 'y': 35.8}))
E(t({'type': 'checkpoint', 'id': 'act4.cp.k05_mid', 'x': 948.6, 'y': 33.8}))
E(t({'type': 'sanctuary', 'id': 'act4.sanctuary.last_breath', 'label': 'Último Respiro', 'x': 992.5, 'y': F, 'style': 'shrine_petals',
     'requiresFlag': CHASE}))
E(t({'type': 'mutagen', 'id': 'act4.mutagen.mandates_pit', 'x': 895.0, 'y': 10.6, 'amount': 3}))
E(t({'type': 'blocked', 'id': 'act4.block.b01_kael', 'label': 'B01 · Cámara de las Espadas Hermanas', 'x': 1002.5, 'y': F + .8}))
# the containment membranes (barrier opens them, a parry longer)
E(t({'type': 'pressure_gate', 'id': 'act4.k01.membrane', 'x': 859.6, 'y': F, 'h': 4.2, 'tx': 2.6, 'ty': 7.0, 'style': 'west', 'label': WAVE_HINT}))
E(t({'type': 'pressure_gate', 'id': 'act4.k02.membrane', 'x': 896.0, 'y': 29.0, 'h': 4.6, 'tx': 2.4, 'ty': 12.0, 'style': 'west'}))
E(t({'type': 'pressure_gate', 'id': 'act4.k05.membrane_a', 'x': 952.4, 'y': 33.8, 'h': 6.4, 'tx': 2.2, 'ty': 9.0, 'style': 'west'}))
E(t({'type': 'pressure_gate', 'id': 'act4.k05.membrane_b', 'x': 970.5, 'y': 36.6, 'h': 3.8, 'tx': 2.0, 'ty': 9.0, 'style': 'west'}))
# K03: the record of the injection (examine)
E(t({'type': 'echo', 'id': 'A4K_MandatesRecordSeen', 'label': 'un registro de contención', 'x': 884.0, 'y': 9.8, 'style': 'act3/window_lab', 'h': 2.6, 'lines': [
    L('Registro', 'Capacidad defensiva amplificada. Autonomía decreciente. Prioridad única: eliminar amenaza.'),
    L('Kael', 'Me dieron fuerza... a cambio de obedecer.')]}))
# K05: the chase and the pieces it owns
E(t({'type': 'collapse_chase', 'id': CHASE, 'x0': 932.0, 'x1': 982.5, 'y': 35.8, 'tx': 925.0, 'ty': F, 'h': 3.6, 'style': 'cyan',
     'lines': [L('Kael', '¡No dejaré que decidas por mí!'), L('Eco de la inyección', 'Cumplir protocolo.')]}))
for i, (x0, x1, top, art) in enumerate(((938.6, 941.6, 35.8, 'pad_c'), (943.0, 946.0, 33.8, 'pad_a'), (956.8, 959.8, 35.4, 'pad_b'),
                                        (961.0, 964.0, 36.6, 'pad_d'), (976.0, 979.0, 35.8, 'pad_e')), 1):
    E(t({'type': 'crumble', 'id': f'{CHASE}/{i:02d}', 'x0': x0, 'x1': x1, 'y': top, 'style': 'act4/' + art, 'h': .06}))
N = d['enemies'].append
N(t({'kind': 'spore', 'profile': 'a4_sprout', 'x': 876.0, 'y': 9.8, 'health': 5, 'zone': 1.0}))            # K03 (optional)
N(t({'kind': 'immune', 'profile': 'a4_echo', 'x': 916.0, 'y': 29.0, 'health': 8, 'zone': 2.0}))           # K04, early in the route

# ------------------------------------------------------------------ scenes IV-K01, IV-K02, IV-K06
D = d['dialogues'].append
D(t({'id': 'A4K_ContainmentSeen', 'x': 855.0, 'y': 40.0, 'w': 1.6, 'h': 4.0, 'requiresFlag': 'FinalRouteKael', 'lines': [
    L('Kael', 'Aún soy yo.'), L('Eco de la inyección', 'Preservar el huésped.')]}))
D(t({'id': 'A4K_ColumnsSeen', 'x': 873.0, 'y': 24.0, 'w': 1.6, 'h': 4.0, 'requiresFlag': 'FinalRouteKael', 'lines': [
    L('Kael', 'Sé defenderlo. Siempre he sabido.')]}))
D(t({'id': 'A4K_LastBreathSeen', 'sequence': 'reveal', 'x': 996.0, 'y': 40.5, 'w': 1.6, 'h': 5.0, 'focusX': 997.0, 'focusY': 39.6, 'zoom': 4.6,
     'requiresFlag': CHASE, 'autosave': True, 'lines': [L('Kael', 'Si me queda una decisión... que sea mía.')]}))
d['objectives'].append(t({'id': 'act4.obj.kael_route', 'text': 'Llega al corazón antes que Cero', 'x': 982.5, 'y': F,
                          'doneFlag': CHASE, 'requires': 'FinalRouteKael'}))

# ------------------------------------------------------------------ dressing: red planes and cyan shields, the magenta of the injection
Dec = g['decor'].append
V = 'act4/'


def piece(style, x, y, h, flip=1, order=-8, color='#FFFFFF', rot=0.0):
    Dec(t({'type': 'piece', 'style': style if '/' in style else V + style, 'x': x, 'y': y, 'h': h, 'order': order, 'scale': flip,
           'color': color, 'rot': rot}))


def light(x, y, w, color, speed=.35, scale=.8):
    Dec(t({'type': 'light', 'x': x, 'y': y, 'w': w, 'scale': scale, 'color': color, 'speed': speed}))


for style, x, y, h, par in (('bg_4', 866.0, 28.0, 16.0, .45), ('bg_1', 890.0, 18.0, 16.0, .45), ('bg_6', 916.0, 33.0, 12.0, .45),
                            ('bg_3', 950.0, 32.0, 14.0, .5), ('bg_5', 994.0, 41.0, 9.0, .45)):
    Dec(t({'type': 'landmark', 'style': V + style, 'x': x, 'y': y, 'h': h, 'scale': par, 'order': -80, 'color': '#A8909CB0'}))
# K01: containment — cold capsules, cyan light
piece('act3/capsule_tall', 854.6, F, 2.0, 1, -9, '#B8E0E8')
piece('vessel_b', 862.0, 41.6, 1.0, -1, -10)
# K02: the radial column of the pulse
piece('pillar_b', 883.5, 21.8, 11.0, 1, -14, '#E8C8D0')
piece('arch_vein_b', 870.0, 33.8 - 3.6, 3.6, 1, -12)
piece('heart_bud', 862.0, 21.8, 2.0, 1, -9)
# K03: the pit of mandates — the record, magenta glow
piece('drip_curtain', 890.0, 17.8 - 2.6, 2.6, -1, -10, '#E8B0D8')
piece('pod_cluster', 900.0, 9.8, 1.4, -1, -6, '#E0B8D8')
# K04: the ring of pressure
piece('valve_great', 916.5, 29.0, 3.4, 1, -12, '#D8F4F4')
piece('wall_column_a', 907.0, 29.0, 11.0, -1, -14)
# K05: hearts and arches the collapse will take
piece('heart_core', 950.0, 40.4 - 3.0, 3.0, 1, -40, '#E0B8C8')
piece('arch_mid', 970.0, 36.6, 3.8, 1, -14, '#E8D8E0')
# K06: the last breath
piece('shrine_b', 999.0, F, 2.6, -1, -9, '#E0F4F4')
piece('glow_sprouts', 986.0, F, .7, 1, -4)
for x, y, w, color, speed in ((858.0, 40.0, 6, '#64DDD7', .45), (878.0, 27.0, 18, '#D87893', .3), (896.0, 31.0, 5, '#64DDD7', .55),
                              (884.0, 12.5, 8, '#C64C93', .35), (918.0, 33.0, 16, '#D87893', .3), (919.6, 30.0, 4, '#64DDD7', .6),
                              (950.0, 36.0, 22, '#D87893', .3), (970.0, 38.0, 5, '#64DDD7', .55), (994.0, 40.0, 10, '#E8FFFF', .2)):
    light(x, y, w, color, speed)
for x, y, w, h, color in ((878, 27, 40, 10, '#D8FFFF'), (884, 14, 40, 8, '#FFD8F0'), (952, 33, 56, 12, '#FFD8E0'), (993, 41, 20, 7, '#F0FFFF')):
    Dec(t({'type': 'motes', 'x': x, 'y': y, 'w': w, 'h': h, 'count': 16, 'color': color, 'order': -3}))

open(path, 'w', encoding='utf-8', newline='\n').write(json.dumps(d, indent=1, ensure_ascii=False))
print('act4 Kael route authored:', len(rooms), 'rooms')
