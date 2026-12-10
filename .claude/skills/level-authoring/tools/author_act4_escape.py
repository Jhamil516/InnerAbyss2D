"""Acto IV — the escape of the route of Cero, rebuilt (2026-11-25). Run LAST, after author_act4_duel.py.
Idempotent: elements tagged "_src": "act4e" are removed before re-adding; it also removes the short C05/C06 of increment 4.
Design: the user's brief (2026-11-25) on top of the guion IV-C05/IV-C06 — six connected sections, no loading screens, one
collapse that follows Cero up, down, left and right; checkpoints at every transition; the post-chase safe point and the
autosave before the duel. Cero's abilities only (double/triple jump, dash incl. in the air, down-strike bounce, Infiltración,
Ruptura orgánica); every mandatory power use has energy right before it, and a restart refills it.

  A  El primer colapso       →  y 50–64,  x 920→982    a chamber that seemed stable; floors that give way
  B  Ascenso vascular        ↑  x 980–1006, y 52→106   zigzag of arcs and branches, a moving membrane, a narrow opening,
                                                          a step only the triple jump reaches; the collapse rises below
  C  Descenso de membranas   →  bridge y 106 (982→1082), then ↓ conduit x 1080–1104 (104→61): drops, a pulsing membrane,
                                                          dash into a side cavity and out, falling chunks, a bounce target
  D  Infiltración y ruptura  →  x 1104→1168: a crumbling chamber over a pit (dash), a +6 step into a low opening (triple),
                                                          an infected veil (Infiltración), energy, a fragile wall (Ruptura),
                                                          a jump and a controlled fall into the next conduit
  E  La arteria invertida    ↑ x 1166–1194 (vascular lift + energy current), ← top band y 124 (contracting bridges),
                                                          ↓ x 1106–1132 — two big changes of direction
  F  El último salto         ↓ the floor gives way through the chamber of D, ← the bottom band y 40: triple jump, dash,
                                                          Infiltración, Ruptura, the last jump into the Antesala de la Espada
  C06 Antesala de la Espada  x 1042–1074, floor 37.8 — the last safe point (the camera pulls away), free sanctuary,
                             the sister blade (IV-C06); B01 opens on its east side (the mouths of B01 are now symmetric)
usage: python author_act4_escape.py <path to SC_Act1_Prototype.json>"""
import json, sys

path = sys.argv[1]
d = json.loads(open(path, encoding='utf-8').read())
g = d['geometry']
TAG = 'act4e'
F = 37.8
GROUP = 'act4.chase.green'


def strip(lst):
    return [x for x in (lst or []) if not (isinstance(x, dict) and x.get('_src') == TAG)]


def t(x):
    x['_src'] = TAG
    return x


for key in ('solids', 'platforms', 'movers', 'decor', 'doors', 'gates', 'valves', 'killZones', 'acid', 'pulses', 'currents'):
    g[key] = strip(g.get(key))
g['cave']['carves'] = strip(g['cave']['carves'])
for key in ('areas', 'sectors', 'rooms', 'links', 'entries', 'dialogues', 'objectives', 'enemies'):
    d[key] = strip(d.get(key))

# ------------------------------------------------------------------ remove the short C05 / C06 of increment 4
near = lambda a, b: abs(a - b) < .01
old_solids = [(920, 930, 53.8, 50), (920, 988, 66, 64), (948, 956, 49.8, 46), (971, 975, 55.4, 52), (981, 1004, 49.8, 46),
              (986, 1006, 60, 58), (986, 988, 64, 60)]
g['solids'] = [s for s in g['solids'] if not (s.get('_src') == 'act4c' and any(
    near(s['x0'], a) and near(s['x1'], b) and near(s['top'], c) and near(s['bottom'], e) for a, b, c, e in old_solids))]
# the east wall of B01 (increment 6) becomes a wall with a doorway
g['solids'] = [s for s in g['solids'] if not (s.get('_src') == 'act4d' and near(s['x0'], 1040) and near(s['x1'], 1042) and near(s['bottom'], 33.8))]
g['cave']['carves'] = [c for c in g['cave']['carves'] if not (c.get('_src') == 'act4c' and c['x0'] >= 917.9)]
g['decor'] = [x for x in g['decor'] if not (x.get('_src') == 'act4c' and x.get('x', 0) > 918.5)]
old_entries = ('act4.cp.c05_start', 'act4.cp.c05_mid', 'act4.sanctuary.anteroom_cero', 'act4.block.b01_cero', GROUP)
d['entries'] = [e for e in d['entries'] if not (e.get('_src') == 'act4c' and (e.get('id') in old_entries or str(e.get('id', '')).startswith(GROUP + '/')))]
d['dialogues'] = [x for x in d['dialogues'] if not (x.get('_src') == 'act4c' and x.get('id') == 'A4C_AnteroomSeen')]
d['objectives'] = [x for x in d['objectives'] if not (x.get('_src') == 'act4c' and x.get('id') == 'act4.obj.cero_route')]
d['rooms'] = [r for r in d['rooms'] if r.get('id') not in ('a4c05', 'a4c06')]
d['links'] = [l for l in d['links'] if not (l.get('a') in ('a4c05', 'a4c06') or l.get('b') in ('a4c05', 'a4c06'))]
for s in d['sectors']:
    if s['id'] == 'act4.sector.sanctuary':
        top = max(s['y'] + s['h'], 138)
        s['w'] = max(s['w'], 1200 - s['x'])
        s['h'] = top - s['y']

# ------------------------------------------------------------------ rooms (the map) and links
rooms = [
    ('a4c05a', 'C05 · Derrumbe Verde — A · El primer colapso', 918.0, 982.0, 44.2, 66.0),
    ('a4c05b', 'C05 · Derrumbe Verde — B · Ascenso vascular', 980.0, 1006.0, 51.2, 114.0),
    ('a4c05c', 'C05 · Derrumbe Verde — C · Descenso de las membranas', 1004.0, 1106.0, 61.0, 114.0),
    ('a4c05d', 'C05 · Derrumbe Verde — D · Infiltración y ruptura', 1104.0, 1194.0, 51.0, 80.0),
    ('a4c05e', 'C05 · Derrumbe Verde — E · La arteria invertida', 1104.0, 1196.0, 80.0, 134.0),
    ('a4c05f', 'C05 · Derrumbe Verde — F · El último salto', 1072.0, 1136.0, 36.0, 57.0),
    ('a4c06', 'C06 · Antesala de la Espada', 1042.0, 1074.0, 37.2, 56.0),
]
for rid, name, x0, x1, y0, y1 in rooms:
    d['rooms'].append(t({'id': rid, 'name': name, 'area': 'sanctuary', 'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1}))
for a, b, kind, flag in (('a4c04', 'a4c05a', 'path', 'act4.c04.rupture_wall'), ('a4c05a', 'a4c05b', 'vertical', None),
                         ('a4c05b', 'a4c05c', 'vertical', None), ('a4c05c', 'a4c05d', 'vertical', None), ('a4c05d', 'a4c05e', 'vertical', None),
                         ('a4c05e', 'a4c05f', 'vertical', None), ('a4c05f', 'a4c06', 'path', GROUP), ('a4c06', 'a4b01', 'path', GROUP)):
    link = {'a': a, 'b': b, 'kind': kind}
    if flag: link['requiresFlag'] = flag
    d['links'].append(t(link))

S = lambda x0, x1, top, bottom: g['solids'].append(t({'x0': x0, 'x1': x1, 'top': top, 'bottom': bottom}))


def P(x0, x1, top, art=None, kind='nodule', art_top=.06):
    p = {'x0': x0, 'x1': x1, 'top': top, 'kind': kind}
    if art:
        p['art'] = 'act4/' + art
        p['artTop'] = art_top
    g['platforms'].append(t(p))


E = d['entries'].append
L = lambda s, x: {'speaker': s, 'text': x}


def crumble(section, i, x0, x1, top, art='pad_c', solid=False):
    E(t({'type': 'crumble', 'id': f'{section}/{i:02d}', 'x0': x0, 'x1': x1, 'y': top, 'style': 'act4/' + art,
         'h': .06 if art.startswith('pad') else .08, 'final': solid}))


def section(sid, trigger, tw, th, direction, span, front, finish, speed, zoom, kill=0.0, lead=8.0, final=False, chained=True, lines=None):
    E(t({'type': 'collapse_section', 'id': sid, 'group': GROUP, 'x': trigger[0], 'y': trigger[1], 'w': tw, 'amount': int(th),
         'dx': direction[0], 'dy': direction[1], 's0': span[0], 's1': span[1], 'tx': front[0], 'ty': front[1],
         'fx': finish[0], 'fy': finish[1], 'h': speed, 'zoom': zoom, 'kill': kill, 'lead': lead, 'final': final, 'chained': chained,
         'style': 'green', 'lines': lines or []}))


def cp(cid, x, y):
    E(t({'type': 'checkpoint', 'id': cid, 'x': x, 'y': y}))


def energy(x, y):
    E(t({'type': 'node_energy', 'id': f'act4.esc.energy.{x:.0f}', 'x': x, 'y': y}))


def pulse(x0, x1, top, on=2.2, off=1.1, phase=0.0):
    g['pulses'].append(t({'x0': x0, 'x1': x1, 'top': top, 'on': on, 'off': off, 'phase': phase}))


# ================================================================== A · El primer colapso (→)
S(920.0, 932.0, 53.8, 50.0)                      # the chamber that seemed stable
S(920.0, 980.0, 66.0, 64.0)                      # its vault (the old ceiling, shortened to open the shaft)
S(942.0, 946.0, 57.4, 54.0)
S(955.5, 962.0, 53.4, 50.0)
cp('act4.cp.esc_a', 925.0, 53.8)
cp('act4.cp.esc_a_mid', 958.5, 53.4)
section('act4.esc.a', (931.0, 56.0), 3.0, 6, (1, 0), (44.0, 66.0), (913.0, 54.0), (982.0, 51.8), 4.6, 7.2, kill=46.5, chained=False,
        lines=[L('Cero', 'No puedo detenerlo... ¡todavía no!')])
for i, (x0, x1, top, art) in enumerate(((932.6, 936.2, 53.8, 'pad_c'), (937.2, 940.8, 55.6, 'pad_a'), (947.5, 950.5, 55.4, 'pad_b'),
                                        (951.5, 954.5, 53.4, 'pad_d'), (963.5, 966.5, 55.4, 'pad_c'), (967.5, 970.5, 57.4, 'pad_a'),
                                        (971.5, 974.5, 55.4, 'pad_e'), (975.5, 978.6, 53.4, 'pad_b')), 1):
    crumble('act4.esc.a', i, x0, x1, top, art)

# ================================================================== B · Ascenso vascular (↑)
S(980.0, 1004.0, 51.8, 46.0)                     # the foot of the shaft (and the roof of K06 below)
S(978.0, 982.0, 112.0, 58.0)                     # west wall
S(1004.0, 1006.0, 104.0, 46.0)                   # east wall (closes the old upper mouth of B01; the bridge passes above)
cp('act4.cp.esc_b', 986.0, 51.8)
section('act4.esc.b', (992.0, 53.6), 22.0, 3, (0, 1), (980.0, 1006.0), (992.0, 43.5), (989.0, 105.8), 2.9, 8.0, lead=8.5)
P(984.0, 987.5, 55.8, 'pad_c')                   # +4
crumble('act4.esc.b', 1, 990.5, 994.0, 57.8, 'pad_a')
P(997.5, 1001.5, 61.4, 'bridge_arch_b', art_top=.05)
crumble('act4.esc.b', 2, 992.0, 995.5, 65.0, 'pad_d')
P(984.5, 988.0, 67.4, 'plat_bud', art_top=.2)    # a branch (dash across from the crumbling pad)
g['movers'].append(t({'id': 'act4.esc.b.membrane', 'x0': 986.0, 'y0': 71.4, 'x1': 995.5, 'y1': 71.4, 'w': 2.6, 'speed': 2.2, 'pause': .6}))
P(999.0, 1002.5, 75.4, 'pad_b')                  # +4 from the moving membrane
S(982.0, 996.5, 80.2, 79.4)                      # a slab with a narrow opening (996.5–1000.5)
S(1000.5, 1004.0, 80.2, 79.4)
cp('act4.cp.esc_b_mid', 989.0, 80.2)
crumble('act4.esc.b', 3, 985.0, 988.5, 84.2, 'pad_c')
P(992.0, 996.0, 88.2, 'pad_b')
# playtest 2026-12-10 («no se puede subir arriba»): the +5.8 step needed a perfect triple jump and the top ledge was a solid
# slab right over the last pad (every jump hit it from below). Now +4 steps and a one-way top ledge.
P(999.5, 1003.0, 92.2, 'pad_d')                  # +4
crumble('act4.esc.b', 4, 992.0, 995.5, 96.2, 'pad_a')
P(984.0, 987.5, 100.2, 'pad_e')
P(989.0, 992.0, 103.2, 'pad_b')                  # +3, under the top ledge
P(982.0, 996.0, 106.0, 'plat_long', art_top=.12)  # the top ledge (one-way: it is reached from below)

# ================================================================== C · Descenso de las membranas (→ bridge, ↓ conduit)
S(980.0, 1106.0, 116.0, 114.0)                   # the vault over the bridge
cp('act4.cp.esc_c', 987.0, 106.0)
section('act4.esc.c1', (990.0, 108.0), 6.0, 4, (1, 0), (100.0, 116.0), (978.0, 106.0), (1078.0, 104.4), 4.8, 7.0, kill=98.0)
for i, (x0, x1, top) in enumerate(((996.8, 1000.6, 106.0), (1001.6, 1005.4, 106.0), (1013.0, 1016.6, 107.8), (1017.6, 1021.0, 109.6),
                                   (1022.0, 1025.6, 107.8), (1034.0, 1037.6, 106.0), (1044.0, 1047.6, 104.4), (1048.6, 1052.2, 104.4),
                                   (1061.0, 1064.6, 104.4), (1065.6, 1069.2, 104.4)), 1):
    crumble('act4.esc.c1', i, x0, x1, top, 'bridge_arch_c' if i % 3 == 0 else 'pad_b')
S(1006.4, 1012.0, 106.0, 104.8)                  # vascular supports of the bridge
S(1026.6, 1033.0, 106.0, 104.8)
cp('act4.cp.esc_c_mid', 1030.0, 106.0)
pulse(1038.6, 1043.0, 106.0, 2.2, 1.0)           # a membrane that contracts
S(1053.2, 1060.0, 104.4, 103.2)
S(1070.0, 1082.0, 104.4, 103.2)                  # the lip of the conduit
cp('act4.cp.esc_c2', 1074.0, 104.4)
section('act4.esc.c2', (1078.0, 106.0), 4.0, 4, (0, -1), (1078.0, 1106.0), (1092.0, 117.5), (1092.0, 63.0), 3.6, 8.0, lead=8.5)
S(1078.0, 1080.0, 103.2, 92.6)                   # west wall with two openings (into the side cavity and back)
S(1078.0, 1080.0, 83.4, 80.6)
S(1078.0, 1080.0, 74.4, 61.0)
S(1104.0, 1106.0, 124.0, 80.0)                   # east wall (also the west wall of E3)
S(1066.0, 1068.0, 94.0, 73.0)                    # the cavity
S(1066.0, 1078.0, 94.0, 92.6)
S(1071.0, 1078.0, 84.0, 83.0)
S(1068.0, 1078.0, 75.0, 74.0)
S(1084.0, 1090.0, 98.4, 97.4)
pulse(1094.0, 1100.0, 94.4, 2.2, 1.1)            # a membrane that closes
crumble('act4.esc.c2', 1, 1086.0, 1091.0, 89.4, 'pad_c')
S(1080.0, 1085.0, 85.0, 84.0)                    # dash west into the cavity from here
energy(1074.0, 84.0)
S(1080.0, 1088.0, 75.0, 74.0)                    # back out east (dash) into the conduit
crumble('act4.esc.c2', 2, 1092.0, 1097.0, 70.0, 'pad_a')
S(1084.0, 1090.0, 66.0, 65.0)
S(1080.0, 1110.0, 61.0, 57.0)                    # the bottom of the conduit, the floor of D
for x, top, period in ((1088.0, 103.0, 2.6), (1098.0, 103.0, 3.1), (1094.0, 88.0, 2.8)):
    E(t({'type': 'falling_hazard', 'id': f'act4.esc.c2.fall.{x:.0f}', 'x': x, 'y': top, 'h': period, 'style': 'act4.esc.c2'}))
d['enemies'].append(t({'kind': 'spore', 'profile': 'a4_sprout', 'x': 1087.0, 'y': 66.0, 'health': 3, 'zone': .6}))   # a bounce target

# ================================================================== D · Infiltración y ruptura (→)
cp('act4.cp.esc_d', 1094.0, 61.0)
section('act4.esc.d', (1100.0, 63.0), 6.0, 4, (1, 0), (51.0, 80.0), (1086.0, 61.0), (1168.0, 55.0), 4.3, 7.0, kill=52.0)
for i, (x0, x1, top) in enumerate(((1111.0, 1114.0, 61.0), (1116.5, 1119.5, 61.6), (1122.0, 1125.0, 61.0)), 1):
    crumble('act4.esc.d', i, x0, x1, top, 'pad_d' if i == 2 else 'pad_c')     # the crumbling chamber over the pit
S(1126.0, 1134.0, 61.0, 57.0)
S(1134.0, 1146.0, 67.0, 57.0)                    # +6 into the low opening (triple jump)
S(1131.0, 1146.0, 80.0, 72.0)                    # the low roof of the opening
g['gates'].append(t({'id': 'act4.esc.d.veil', 'kind': 'dense', 'x': 1141.0, 'y': 67.0, 'h': 5.0, 'w': 1.0}))
cp('act4.cp.esc_d_mid', 1137.5, 67.0)
S(1146.0, 1160.0, 61.0, 57.0)
energy(1148.5, 61.0)
energy(1150.5, 61.0)
g['gates'].append(t({'id': 'act4.esc.d.rupture', 'kind': 'fragile', 'x': 1155.0, 'y': 61.0, 'h': 17.0, 'w': 1.2}))
S(1158.0, 1166.0, 52.4, 48.0)                    # the dip before the artery: shallow, a fall there costs time, never a trap
S(1104.0, 1106.0, 80.0, 78.0)                    # the roof of D (its middle gives way in F)
S(1146.0, 1168.0, 80.0, 78.0)

# ================================================================== E · La arteria invertida (↑ ← ↓)
S(1166.0, 1194.0, 55.0, 51.0)                    # the foot of the artery
S(1164.0, 1166.0, 122.0, 80.0)
S(1194.0, 1196.0, 136.0, 40.0)
cp('act4.cp.esc_e', 1172.0, 55.0)
section('act4.esc.e1', (1180.0, 57.0), 28.0, 3, (0, 1), (1166.0, 1194.0), (1180.0, 47.0), (1180.0, 123.6), 3.1, 8.2, lead=8.5)
g['movers'].append(t({'id': 'act4.esc.e.lift', 'x0': 1167.0, 'y0': 55.0, 'x1': 1167.0, 'y1': 86.0, 'w': 3.0, 'speed': 3.2, 'pause': 2.6}))
# the lift is not the only way up: tissue ledges zig-zag along the artery (≤ 4.4 u apart, a double jump)
for i, (lx0, lx1, ly) in enumerate(((1176.0, 1180.0, 59.6), (1182.0, 1186.0, 64.0), (1176.0, 1180.0, 68.4), (1182.0, 1186.0, 72.8),
                                     (1176.0, 1180.0, 77.2), (1182.0, 1186.0, 81.6), (1176.0, 1180.0, 86.0))):
    P(lx0, lx1, ly, 'plat_small' if i % 2 else 'plat_bud', art_top=.12)
S(1170.0, 1176.0, 88.0, 87.0)
cp('act4.cp.esc_e_mid', 1173.0, 88.0)
crumble('act4.esc.e1', 1, 1179.0, 1183.0, 92.0, 'pad_b')
g['currents'].append(t({'id': 'act4.esc.e.current', 'x0': 1184.0, 'x1': 1192.0, 'y0': 92.0, 'y1': 126.5, 'lift': 7.5, 'descend': -1.6}))
P(1178.0, 1188.0, 124.0, 'plat_long', art_top=.12)
S(1104.0, 1196.0, 134.0, 132.0)                  # the vault of the top band
section('act4.esc.e2', (1186.0, 126.0), 6.0, 4, (-1, 0), (120.0, 134.0), (1200.0, 124.0), (1121.0, 122.4), 4.6, 7.0, kill=116.0)
pulse(1171.0, 1176.5, 124.0, 2.0, 1.0)            # contracting bridges
crumble('act4.esc.e2', 1, 1164.0, 1169.0, 125.6, 'pad_c')
crumble('act4.esc.e2', 2, 1157.5, 1162.0, 127.2, 'pad_a')
S(1148.0, 1155.5, 127.2, 126.0)
cp('act4.cp.esc_e2_mid', 1151.0, 127.2)
pulse(1141.0, 1146.0, 125.6, 2.0, 1.0, 1.2)
crumble('act4.esc.e2', 3, 1135.0, 1139.5, 124.0, 'pad_d')
crumble('act4.esc.e2', 4, 1129.0, 1133.5, 122.4, 'pad_b')
S(1118.0, 1128.0, 122.4, 121.4)                  # over the shaft of E3
S(1132.0, 1134.0, 121.0, 80.0)
section('act4.esc.e3', (1121.0, 123.4), 6.0, 4, (0, -1), (1104.0, 1134.0), (1119.0, 134.0), (1117.0, 92.0), 3.7, 8.0, lead=8.5)
crumble('act4.esc.e3', 1, 1108.0, 1113.0, 116.0, 'pad_c')
S(1120.0, 1126.0, 110.0, 109.0)
crumble('act4.esc.e3', 2, 1109.0, 1114.0, 103.0, 'pad_a')
pulse(1120.0, 1126.0, 97.0, 2.2, 1.0)
S(1112.0, 1122.0, 90.0, 89.0)                    # the last ledge over the floor that will give way

# ================================================================== F · El último salto (↓ ←)
cp('act4.cp.esc_f', 1117.0, 90.0)
section('act4.esc.f1', (1117.0, 91.5), 10.0, 3, (0, -1), (1104.0, 1134.0), (1117.0, 100.0), (1117.0, 42.5), 4.0, 8.4, lead=7.0)
for i, (x0, x1) in enumerate(((1106.0, 1112.5), (1112.5, 1119.0), (1119.0, 1125.5), (1125.5, 1131.0)), 1):
    # the roof of D / the floor of E3: a solid slab that cracks and gives way under Cero's feet (and grows back for a retry)
    E(t({'type': 'crumble', 'id': f'act4.esc.f1.slab{i}', 'x0': x0, 'x1': x1, 'y': 80.0, 'style': 'act4/plat_long', 'h': .12, 'final': True}))
S(1100.0, 1134.0, 40.0, 36.0)                    # the bottom band, under D
S(1134.0, 1136.0, 57.0, 36.0)
S(1042.0, 1080.0, 58.0, 56.0)                    # the roof of the bottom band and of the Antesala
cp('act4.cp.esc_f2', 1120.0, 40.0)
section('act4.esc.f2', (1118.0, 42.0), 16.0, 4, (-1, 0), (36.0, 58.0), (1140.0, 40.0), (1068.0, 37.8), 4.8, 7.6, kill=33.0, final=True)
S(1094.0, 1100.0, 46.0, 36.0)                    # +6: the triple jump
crumble('act4.esc.f2', 1, 1085.5, 1089.5, 46.0, 'pad_c')                      # 4.5 u: dash
S(1084.0, 1094.0, 32.0, 30.0)                    # the bottom of the last pit (a fall is a hit)
S(1074.0, 1084.0, 46.0, 36.0)
cp('act4.cp.esc_f2_mid', 1083.0, 46.0)
g['gates'].append(t({'id': 'act4.esc.f.veil', 'kind': 'dense', 'x': 1082.0, 'y': 46.0, 'h': 11.0, 'w': 1.0}))
energy(1080.2, 46.0)
energy(1078.6, 46.0)
g['gates'].append(t({'id': 'act4.esc.f.rupture', 'kind': 'fragile', 'x': 1076.0, 'y': 46.0, 'h': 10.0, 'w': 1.2}))

# ================================================================== C06 · Antesala de la Espada
S(1040.0, 1074.0, F, 33.8)
S(1040.0, 1042.0, 62.0, 43.2)                    # B01's east wall, now with a doorway (the mouth of the route of Cero)
E(t({'type': 'sanctuary', 'id': 'act4.sanctuary.anteroom_cero', 'label': 'Antesala de la Espada', 'x': 1058.0, 'y': F, 'style': 'shrine_petals',
     'requiresFlag': GROUP}))
d['dialogues'].append(t({'id': 'A4C_AnteroomSeen', 'sequence': 'reveal', 'x': 1050.0, 'y': 40.5, 'w': 1.6, 'h': 5.0, 'focusX': 1049.0,
                         'focusY': 39.6, 'zoom': 4.6, 'requiresFlag': GROUP, 'autosave': True, 'lines': [
    L('Cero', 'Me la diste para que pudiera defenderme.'), L('Cero', 'Nunca pensé que tendría que levantarla contra ti.')]}))
# before the duel's objective (QA 2026-12-10): the HUD takes the first step after the last one done, so an escape listed
# after the duel left no objective — and the HUD fell back to the first prototype's «Encuentra la muestra biológica»
_cero_route = t({'id': 'act4.obj.cero_route', 'text': 'Escapa del derrumbe hasta la Antesala de la Espada', 'x': 1068.0, 'y': F,
                 'doneFlag': GROUP, 'requires': 'FinalRouteCero'})
_duel_at = next((i for i, o in enumerate(d['objectives']) if o.get('id') == 'act4.obj.duel'), None)
if _duel_at is None: d['objectives'].append(_cero_route)
else: d['objectives'].insert(_duel_at, _cero_route)
for x0, x1, y0, y1, rnd in ((920.0, 982.2, 45.0, 64.0, 2.0), (982.0, 1004.2, 52.0, 114.0, 1.5), (982.0, 1104.2, 100.0, 114.0, 1.8),
                            (1066.0, 1104.2, 61.0, 104.0, 1.2), (1104.0, 1168.2, 57.0, 78.0, 1.5), (1166.0, 1194.2, 55.0, 132.0, 1.5),
                            (1104.0, 1196.2, 122.0, 132.0, 1.5), (1106.0, 1132.2, 80.0, 122.0, 1.2), (1110.0, 1126.2, 40.0, 61.0, .8),
                            (1074.0, 1134.2, 36.0, 56.0, 1.5), (1042.0, 1074.2, 38.0, 56.0, 1.5),
                            # the cave is solid wherever it is not carved: the openings and the real pits of the escape
                            (1106.0, 1132.0, 77.0, 81.0, .3),      # F1: the floor of E3 / roof of D gives way into the chamber
                            (1038.0, 1044.0, 38.0, 43.2, .2),      # the east mouth of B01
                            (1006.0, 1070.0, 94.0, 101.0, 1.0),    # under the bridge of C1 (a fall is a hit)
                            (1134.0, 1192.0, 108.0, 123.0, 1.0),   # under the top band of E2
                            (1158.0, 1166.0, 52.4, 58.0, .4),      # the dip at the end of D
                            (1084.0, 1094.0, 29.0, 37.0, .4)):     # the last pit of F2
    g['cave']['carves'].append(t({'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1, 'round': rnd}))

# ------------------------------------------------------------------ dressing: the host coming apart, greener the deeper the escape
Dec = g['decor'].append
V = 'act4/'


def piece(style, x, y, h, flip=1, order=-8, color='#FFFFFF', rot=0.0):
    Dec(t({'type': 'piece', 'style': V + style, 'x': x, 'y': y, 'h': h, 'order': order, 'scale': flip, 'color': color, 'rot': rot}))


def light(x, y, w, color, speed=.35, scale=.8):
    Dec(t({'type': 'light', 'x': x, 'y': y, 'w': w, 'scale': scale, 'color': color, 'speed': speed}))


for style, x, y, h, par in (('bg_6', 950.0, 56.0, 16.0, .45), ('bg_2', 993.0, 82.0, 30.0, .5), ('bg_5', 1040.0, 108.0, 14.0, .45),
                            ('bg_3', 1092.0, 84.0, 30.0, .5), ('bg_4', 1135.0, 68.0, 16.0, .45), ('bg_1', 1180.0, 92.0, 30.0, .5),
                            ('bg_6', 1150.0, 128.0, 12.0, .45), ('bg_2', 1119.0, 100.0, 28.0, .5), ('bg_5', 1100.0, 47.0, 14.0, .45),
                            ('bg_1', 1058.0, 47.0, 14.0, .45)):
    Dec(t({'type': 'landmark', 'style': V + style, 'x': x, 'y': y, 'h': h, 'scale': par, 'order': -80, 'color': '#A8909CB0'}))
# A: the chamber, the first heart that beats too hard
piece('heart_core', 926.0, 64.0 - 6.0, 6.0, 1, -40, '#E8B8C8')
piece('arch_great', 958.0, 53.4, 8.0, 1, -16, '#E8C8D0')
piece('hanging_pods_b', 972.0, 64.0 - 3.0, 3.0, -1, -10)
# B: vascular arches, roots and organic walls up the shaft
piece('pillar_d', 981.6, 51.8, 54.0, 1, -14, '#E0C0C8')
piece('wall_column_b', 1003.0, 60.0, 22.0, -1, -14)
piece('arch_vein_a', 993.0, 80.2 - 5.0, 5.0, 1, -12)
piece('vessel_b', 993.0, 100.0, 1.6, 1, -10)
piece('drip_curtain', 990.0, 114.0 - 3.0, 3.0, 1, -10)
# C: the bridge and its natural supports; the conduit of membranes
piece('bridge_arch_a', 1009.0, 104.8, 4.0, 1, -12)
piece('bridge_arch_b', 1030.0, 104.8, 4.0, -1, -12)
piece('pillar_c', 1009.0, 62.0, 42.0, 1, -18, '#C8A0B0')
piece('pillar_a', 1030.0, 62.0, 42.0, -1, -18, '#C8A0B0')
piece('drip_b', 1092.0, 104.0 - 3.0, 3.0, 1, -10, '#C8E8B0')
piece('heart_cluster', 1072.0, 92.6 - 2.6, 2.6, 1, -10, '#D8F0C0')
# D: the crumbling chamber, the opening, the veil, the wall
piece('arch_mid', 1118.0, 57.0, 8.0, 1, -16, '#E8C8D0')
piece('valve_mid', 1140.0, 67.0, 2.6, 1, -9, '#D8FFD8')
piece('vent_steam_b', 1150.0, 61.0, 2.0, -1, -8)
# E: the inverted artery — a vessel that turned on itself
piece('arch_vein_b', 1180.0, 124.0 - 6.0, 6.0, -1, -12, '#E0FFE0')
piece('vessel_a', 1172.0, 104.0, 2.2, 1, -10)
piece('hanging_pods', 1150.0, 132.0 - 3.0, 3.0, 1, -10, '#D8F0D0')
# F: the bottom band and the last jump
piece('arch_great', 1104.0, 40.0, 9.0, -1, -16, '#D8E8D0')
piece('heart_bud', 1088.0, 32.0, 3.0, 1, -9, '#C8E8B0')
# C06: silence, a single shrine of light
piece('arch_mid', 1052.0, F, 7.0, -1, -14, '#E8F0E8')
piece('glow_sprouts', 1046.0, F, .7, 1, -4)
for x, y, w, color, speed in ((926.0, 58.0, 14, '#FF9AB4', .5), (958.0, 57.0, 18, '#D87893', .3), (993.0, 70.0, 22, '#D87893', .3),
                              (993.0, 96.0, 18, '#A8E070', .4), (1030.0, 108.0, 22, '#A8E070', .35), (1092.0, 92.0, 18, '#8AEA64', .4),
                              (1072.0, 82.0, 6, '#8AEA64', .6), (1140.0, 70.0, 10, '#8AEA64', .5), (1155.0, 68.0, 6, '#C8FF90', .6),
                              (1180.0, 100.0, 22, '#8AEA64', .4), (1150.0, 128.0, 22, '#9CFF7A', .35), (1119.0, 104.0, 18, '#9CFF7A', .4),
                              (1100.0, 46.0, 22, '#7AEA64', .35), (1058.0, 44.0, 12, '#E8FFF0', .2)):
    light(x, y, w, color, speed)
for x, y, w, h, color in ((950, 56, 60, 14, '#FFD8E0'), (993, 82, 22, 60, '#E8FFD8'), (1045, 108, 120, 10, '#E0FFC8'),
                          (1092, 84, 26, 44, '#E0FFC8'), (1135, 68, 64, 20, '#E0FFC8'), (1180, 92, 28, 70, '#D8FFC8'),
                          (1150, 128, 90, 10, '#D8FFC8'), (1100, 46, 60, 18, '#D8FFC8'), (1058, 46, 30, 16, '#F0FFF4')):
    Dec(t({'type': 'motes', 'x': x, 'y': y, 'w': w, 'h': h, 'count': 18, 'color': color, 'order': -3}))

open(path, 'w', encoding='utf-8', newline='\n').write(json.dumps(d, indent=1, ensure_ascii=False))
print('act4 escape of Cero authored:', len(rooms), 'rooms')
