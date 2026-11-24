"""Acto IV — Santuario del Pulso, increment 4: the route of Cero «La creación» (C01–C06). Run after author_act4_choice.py.
Idempotent: elements tagged "_src": "act4c" are removed before re-adding.
Design: 09_docs/Acto_4/INNER_ABYSS_Acto_IV_Guion_Completo.md §3.2, escenas IV-C01…IV-C06 (the duel IV-C07 is increment 6).
The route climbs: Cero's world lies above y 42 east of IV08 (Kael's route will lie below it).
  C01 Conducto de Infiltración  floor 45.8 (x 852–880) — two membranes that recognise Cero (Infiltración), alone; a hole
                                in the floor of the junction drops into C03, the spine above is C02
  C02 Espina del Huésped        shaft (x 870–890) 45.8 → 61.8 — spine pads, a fragile branch, a last step only a triple
                                jump reaches; light checkpoint at its foot
  C03 Fosa de Mutación          floor 37.8 (x 874–904) — optional: a «restored» membrane that glows sick green, Mutágeno,
                                and the way back up into C04
  C04 Arteria Invertida         floor 53.8 (x 890–920) — C02 and C03 converge; a fragile wall only the Ruptura opens
  C05 Derrumbe Verde            x 920–983 — the chase: the collapse advances at a legible speed, pieces of floor warn and
                                fall, an intermediate checkpoint (951), the corridor stays collapsed behind
  C06 Antesala de la Espada     floor 49.8 (x 986–1004) — silence, a free sanctuary, the sister blade (IV-C06); B01 next
usage: python author_act4_cero.py <path to SC_Act1_Prototype.json>"""
import json, sys

path = sys.argv[1]
d = json.loads(open(path, encoding='utf-8').read())
g = d['geometry']
TAG = 'act4c'
UP = 45.8
F = 37.8
CHASE = 'act4.chase.green'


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

# ------------------------------------------------------------------ replace the C01 stub of increment 3
near = lambda a, b: abs(a - b) < .01
g['solids'] = [s for s in g['solids'] if not (s.get('_src') == 'act4b' and (
    (near(s['x0'], 853.2) and near(s['x1'], 868) and near(s['top'], 52) and near(s['bottom'], 50)) or
    (near(s['x0'], 866) and near(s['x1'], 868) and near(s['top'], 50) and near(s['bottom'], UP))))]
g['cave']['carves'] = [c for c in g['cave']['carves'] if not (c.get('_src') == 'act4b' and near(c['x0'], 853) and near(c['y0'], 46))]
d['entries'] = [e for e in d['entries'] if e.get('id') != 'act4.block.c01']
d['rooms'] = [r for r in d['rooms'] if r.get('id') != 'a4c01']
for s in d['sectors']:
    if s['id'] == 'act4.sector.sanctuary':
        s['w'] = max(s['w'], 360)
        s['h'] = max(s['h'], 52)

# ------------------------------------------------------------------ rooms and links
rooms = [
    ('a4c01', 'C01 · Conducto de Infiltración', 852.0, 880.0, 45.2, 52.0),
    ('a4c02', 'C02 · Espina del Huésped', 868.0, 890.0, 52.0, 66.0),
    ('a4c03', 'C03 · Fosa de Mutación', 868.0, 906.0, 37.2, 50.0),
    ('a4c04', 'C04 · Arteria Invertida', 890.0, 920.0, 53.2, 66.0),
    ('a4c05', 'C05 · Derrumbe Verde', 920.0, 986.0, 44.2, 64.0),
    ('a4c06', 'C06 · Antesala de la Espada', 986.0, 1004.0, 49.2, 58.0),
]
for rid, name, x0, x1, y0, y1 in rooms:
    d['rooms'].append(t({'id': rid, 'name': name, 'area': 'sanctuary', 'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1}))
for a, b, kind, flag in (('a4c01', 'a4c02', 'vertical', None), ('a4c01', 'a4c03', 'vertical', None), ('a4c02', 'a4c04', 'path', None),
                         ('a4c03', 'a4c04', 'vertical', None), ('a4c04', 'a4c05', 'path', 'act4.c04.rupture_wall'),
                         ('a4c05', 'a4c06', 'path', CHASE)):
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


# C01: the conduit (its floor west of 868 and the membrane door come from increment 3)
S(853.2, 870.0, 52.0, 50.0)          # low roof of the conduit
S(868.0, 874.5, UP, F)               # floor of the junction over the west end of C03
S(877.5, 880.0, UP, 42.0)            # sill east of the hole into C03
g['gates'].append(t({'id': 'act4.c01.veil_a', 'kind': 'dense', 'x': 859.0, 'y': UP, 'h': 4.2, 'w': 1.0}))
g['gates'].append(t({'id': 'act4.c01.veil_b', 'kind': 'dense', 'x': 865.5, 'y': UP, 'h': 4.2, 'w': 1.0}))
# C02: the spine of the host
S(868.0, 870.0, 66.0, 52.0)          # west wall of the shaft
S(868.0, 922.0, 68.0, 66.0)          # vault over C02 and C04
S(880.0, 890.0, 61.8, 42.0)          # east wall of the shaft; its top is the ledge into C04
P(871.0, 874.5, 49.8, 'pad_b')       # +4 (double jump)
P(870.5, 874.0, 55.8, 'pad_d')       # +2 from the branch; the ledge is +6 from here (triple jump)
# C03: the pit of mutation (optional) and the climb back up into C04
S(868.0, 904.0, F, 33.8)
S(904.0, 906.0, 53.8, 33.8)
for x0, x1, top, art in ((897.0, 900.0, 41.8, 'pad_a'), (900.5, 903.5, 45.8, 'pad_c'), (897.0, 900.0, 49.8, 'pad_b')):
    P(x0, x1, top, art)
P(896.0, 904.0, 53.8, kind='membrane')   # a membrane across the top of the climb, part of the C04 floor
# C04: the inverted artery
S(890.0, 896.0, 53.8, 50.0)
S(904.0, 920.0, 53.8, 50.0)
g['gates'].append(t({'id': 'act4.c04.rupture_wall', 'kind': 'fragile', 'x': 911.0, 'y': 53.8, 'h': 12.2, 'w': 1.2}))
# C05: the green collapse — solid ground at the start, the checkpoint island and the finish; pieces that give way between
S(920.0, 930.0, 53.8, 50.0)
S(920.0, 988.0, 66.0, 64.0)
S(918.0, 988.0, 44.8, 42.0)          # the low floor of the corridor (a fall costs time: the collapse catches up)
S(948.0, 956.0, 49.8, 46.0)          # the intermediate checkpoint
S(971.0, 975.0, 55.4, 52.0)
# C06: the antechamber of the sword
S(981.0, 1004.0, 49.8, 46.0)
S(986.0, 1006.0, 60.0, 58.0)
S(986.0, 988.0, 64.0, 60.0)
S(1004.0, 1006.0, 58.0, 46.0)        # B01 is the duel (increment 6)
for x0, x1, y0, y1, rnd in ((853.0, 870.2, 46.0, 50.0, .6), (870.0, 880.2, 46.0, 66.0, 1.2), (870.0, 890.2, 56.0, 66.0, 1.5),
                            (874.5, 877.5, 42.0, 46.0, .3), (874.5, 904.2, 38.0, 42.0, .6), (890.0, 904.2, 38.0, 54.0, 1.2),
                            (890.0, 920.2, 54.0, 66.0, 2.0), (920.0, 988.2, 45.0, 64.0, 2.0), (986.0, 1004.2, 50.0, 58.0, 1.5)):
    g['cave']['carves'].append(t({'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1, 'round': rnd}))

# ------------------------------------------------------------------ entries
E = d['entries'].append
L = lambda s, x: {'speaker': s, 'text': x}
E(t({'type': 'checkpoint', 'id': 'act4.cp.c02', 'x': 872.0, 'y': UP}))
E(t({'type': 'checkpoint', 'id': 'act4.cp.c05_start', 'x': 921.5, 'y': 53.8}))
E(t({'type': 'checkpoint', 'id': 'act4.cp.c05_mid', 'x': 951.5, 'y': 49.8}))
E(t({'type': 'sanctuary', 'id': 'act4.sanctuary.anteroom_cero', 'label': 'Antesala de la Espada', 'x': 991.5, 'y': 49.8, 'style': 'shrine_petals',
     'requiresFlag': CHASE}))
E(t({'type': 'mutagen', 'id': 'act4.mutagen.mutation_pit', 'x': 893.0, 'y': 38.6, 'amount': 3}))
E(t({'type': 'blocked', 'id': 'act4.block.b01_cero', 'label': 'B01 · Cámara de las Espadas Hermanas', 'x': 1002.5, 'y': 50.6}))
# C02: a fragile branch (grows back)
E(t({'type': 'crumble', 'id': 'act4.c02.branch', 'x0': 875.5, 'x1': 879.0, 'y': 53.8, 'style': 'act4/plat_bud', 'h': .2}))
# C03: the «restored» membrane (examine)
E(t({'type': 'echo', 'id': 'A4C_MutationEchoSeen', 'label': 'una membrana restaurada', 'x': 886.0, 'y': F, 'style': 'act4/valve_mid', 'h': 2.4, 'lines': [
    L('Cero', 'Lo intento arreglar... y el mundo me responde así.')]}))
# C05: the chase and the pieces it owns
E(t({'type': 'collapse_chase', 'id': CHASE, 'x0': 924.0, 'x1': 983.0, 'y': 53.8, 'tx': 917.0, 'ty': 49.8, 'h': 3.4, 'style': 'green',
     'lines': [L('Cero', 'No puedo detenerlo... ¡todavía no!')]}))
for i, (x0, x1, top, art) in enumerate(((930.0, 934.0, 53.8, 'pad_c'), (934.4, 938.4, 53.8, 'pad_a'), (939.6, 942.8, 51.8, 'pad_b'),
                                        (944.0, 947.0, 49.8, 'pad_d'), (957.2, 960.4, 52.6, 'pad_c'), (961.8, 965.0, 55.4, 'pad_a'),
                                        (966.6, 969.8, 55.4, 'pad_e'), (976.4, 979.6, 52.6, 'pad_b')), 1):
    E(t({'type': 'crumble', 'id': f'{CHASE}/{i:02d}', 'x0': x0, 'x1': x1, 'y': top, 'style': 'act4/' + art, 'h': .06}))
N = d['enemies'].append
N(t({'kind': 'spore', 'profile': 'a4_sprout', 'x': 881.0, 'y': F, 'health': 5, 'zone': 1.0}))            # C03 (optional)
N(t({'kind': 'macrophage', 'profile': 'a4_crawler', 'x': 907.0, 'y': 53.8, 'health': 6, 'zone': 2.0}))   # C04, early in the route

# ------------------------------------------------------------------ scenes IV-C01, IV-C02, IV-C06
D = d['dialogues'].append
D(t({'id': 'A4C_ConduitSeen', 'x': 855.5, 'y': 47.8, 'w': 1.6, 'h': 4.0, 'requiresFlag': 'FinalRouteCero', 'lines': [
    L('Cero', 'Siempre había alguien detrás de mí.'), L('Cero', 'Tengo que llegar antes que él.')]}))
D(t({'id': 'A4C_SpineSeen', 'x': 872.0, 'y': 48.0, 'w': 1.6, 'h': 4.0, 'requiresFlag': 'FinalRouteCero', 'lines': [
    L('Cero', 'Kael habría dicho que esperara.')]}))
D(t({'id': 'A4C_AnteroomSeen', 'sequence': 'reveal', 'x': 995.0, 'y': 53.0, 'w': 1.6, 'h': 6.0, 'focusX': 996.0, 'focusY': 51.6, 'zoom': 4.8,
     'requiresFlag': CHASE, 'autosave': True, 'lines': [
    L('Cero', 'Me la diste para que pudiera defenderme.'), L('Cero', 'Nunca pensé que tendría que levantarla contra ti.')]}))
d['objectives'].append(t({'id': 'act4.obj.cero_route', 'text': 'Llega al corazón antes que Kael', 'x': 983.0, 'y': 49.8,
                          'doneFlag': CHASE, 'requires': 'FinalRouteCero'}))

# ------------------------------------------------------------------ dressing: green accents over red, the cost of her power
Dec = g['decor'].append
V = 'act4/'


def piece(style, x, y, h, flip=1, order=-8, color='#FFFFFF', rot=0.0):
    Dec(t({'type': 'piece', 'style': V + style, 'x': x, 'y': y, 'h': h, 'order': order, 'scale': flip, 'color': color, 'rot': rot}))


def light(x, y, w, color, speed=.35, scale=.8):
    Dec(t({'type': 'light', 'x': x, 'y': y, 'w': w, 'scale': scale, 'color': color, 'speed': speed}))


for style, x, y, h, par in (('bg_3', 866.0, 54.0, 18.0, .45), ('bg_4', 900.0, 56.0, 16.0, .45), ('bg_6', 940.0, 55.0, 16.0, .5),
                            ('bg_2', 975.0, 54.0, 16.0, .5), ('bg_5', 996.0, 54.0, 12.0, .45)):
    Dec(t({'type': 'landmark', 'style': V + style, 'x': x, 'y': y, 'h': h, 'scale': par, 'order': -80, 'color': '#A8909CB0'}))
# C01: a narrow conduit of membranes
piece('vessel_a', 862.0, 51.4, 1.2, 1, -10)
piece('glow_line', 857.0, UP, .7, 1, -4, '#C8FFC0')
# C02: the spine — columns and roots that look like connected tissue
piece('pillar_d', 869.4, UP, 16.0, 1, -14)
piece('wall_column_b', 885.0, 61.8, 4.2, -1, -12)
piece('arch_vein_a', 879.0, 66.0 - 4.2, 4.2, 1, -12)
piece('bulb_sprout_b', 873.0, 49.8, .8, 1, -4)
# C03: the membrane she restored, sick green
piece('glow_mushroom', 890.0, F, 1.2, -1, -6, '#C8F0A0')
piece('pod_cluster', 876.5, F, 1.4, 1, -6, '#C0E090')
piece('drip_b', 884.0, 42.0 - 2.0, 2.0, 1, -10, '#B8E8A0')
# C04: the inverted artery
piece('arch_vein_c', 897.0, 53.8, 6.0, -1, -14)
piece('vessel_b', 914.0, 64.0, 1.4, 1, -10)
piece('fronds_b', 917.0, 53.8, .9, 1, -4, '#D0F0C0')
# C05: hearts and arches the collapse will take
piece('heart_cluster', 940.0, 64.0 - 2.4, 2.4, 1, -10)
piece('arch_great', 952.0, 49.8, 7.0, 1, -16, '#E8C8D0')
piece('hanging_pods_b', 966.0, 64.0 - 3.0, 3.0, -1, -10)
# C06: silence, a single shrine of light
piece('arch_mid', 997.0, 49.8, 6.0, -1, -14, '#E8F0E8')
piece('glow_sprouts', 999.5, 49.8, .7, 1, -4)
for x, y, w, color, speed in ((858.0, 47.8, 6, '#8AEA64', .5), (875.0, 56.0, 14, '#D87893', .3), (875.0, 50.0, 4, '#8AEA64', .6),
                              (888.0, 40.0, 10, '#A8E070', .25), (905.0, 58.0, 18, '#D87893', .3), (911.0, 56.0, 5, '#8AEA64', .55),
                              (940.0, 56.0, 22, '#D87893', .3), (965.0, 56.0, 22, '#D87893', .3), (995.0, 52.0, 10, '#E8FFF0', .2)):
    light(x, y, w, color, speed)
for x, y, w, h, color in ((875, 56, 16, 18, '#D8FFD0'), (895, 46, 20, 12, '#E0FFC8'), (950, 54, 60, 16, '#FFD8E0'), (995, 53, 16, 8, '#F0FFF4')):
    Dec(t({'type': 'motes', 'x': x, 'y': y, 'w': w, 'h': h, 'count': 16, 'color': color, 'order': -3}))

open(path, 'w', encoding='utf-8', newline='\n').write(json.dumps(d, indent=1, ensure_ascii=False))
print('act4 Cero route authored:', len(rooms), 'rooms')
