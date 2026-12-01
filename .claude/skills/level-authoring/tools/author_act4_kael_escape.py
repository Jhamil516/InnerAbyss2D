"""Acto IV — ruta de Kael «El ciclo continúa»: the escape (K05 «Derrumbe Cian») rebuilt as six connected sections A–F,
below Cero's world, from the column of K04 (x 927, y 35.8) to the floor of K06 «Último Respiro» (x 982–990, y 37.8),
which it reaches from below. Run LAST (after author_act4_escape.py). Idempotent: elements tagged "act4ke" are rebuilt.
Kael has no triple jump: every mandatory step is ≤ 3.4 u (a double jump), gaps ≤ 6 u (a dash); his own tools open the
way — guard/parry (spitting pods, waves of the collapse, containment membranes), Corte purificador (crusts), Impacto de
contención (fracture plates, anchors that wake columns). Energy nodes stand before every mandatory power; a retry refills.
  A  El santuario se rompe   x 926–1004 — the chest pulse, the knee, the collapse; five bands that give way one below the
                             other (→ ← → ← →, 35.8 → −20); cracked floors, falling fragments
  B  Ascenso defensivo       ↑ x 1004–1030 (−20 → 10.6) — ledges ≤ 3.4 apart, rest shelves, pods that spit (block/parry)
  C  Los puentes             → x 1030–1160 — upper route over bridges that break under his weight or with the front,
                             lower route (y 0) past a containment membrane; both meet at x 1148
  D  Descenso fracturado     ↓ x 1160–1192 (3.2 → −70) — fracture plates (Impacto), ledges that fall, a side pocket,
                             a current that lets him sink slowly, pods
  E  Purificación y contención → x 1192–1300 at y −70 — crusts (Corte purificador), waves and a membrane (barrier), an
                             anchor (Impacto) that wakes the column of the east shaft
  F  La última contención    ↑ x 1300–1330 (the great wave; a current), ← the long band y 22 (x 1300 → 990): pods, waves,
                             a crust, dash gaps; an anchor wakes the column into K06 — the conduit collapses behind
usage: python author_act4_kael_escape.py <path to SC_Act1_Prototype.json>"""
import json, sys

path = sys.argv[1]
d = json.loads(open(path, encoding='utf-8').read())
g = d['geometry']
TAG = 'act4ke'
F = 37.8
GROUP = 'act4.chase.cyan'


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

# the sanctuary grows below and east (Kael's world under Cero's)
for s in d['sectors']:
    if s['id'] == 'act4.sector.sanctuary':
        top = max(s['y'] + s['h'], 138)
        s['y'] = min(s['y'], -100)
        s['w'] = max(s['w'], 1340 - s['x'])
        s['h'] = top - s['y']
for a in d['areas']:
    if a['id'] == 'act4.area.sanctuary':
        a['maxX'] = max(a['maxX'], 1340.0)

# ------------------------------------------------------------------ rooms and links
rooms = [
    ('a4k05a', 'K05 · Derrumbe Cian — A · El santuario se rompe', 926.0, 1004.0, -24.0, 40.4),
    ('a4k05b', 'K05 · Derrumbe Cian — B · Ascenso defensivo', 1004.0, 1030.0, -20.0, 18.0),
    ('a4k05c', 'K05 · Derrumbe Cian — C · Los puentes que desaparecen', 1030.0, 1160.0, -4.0, 19.0),
    ('a4k05d', 'K05 · Derrumbe Cian — D · Descenso fracturado', 1160.0, 1210.0, -70.0, 19.0),
    ('a4k05e', 'K05 · Derrumbe Cian — E · Purificación y contención', 1192.0, 1300.0, -74.0, -58.0),
    ('a4k05f', 'K05 · Derrumbe Cian — F · La última contención', 982.0, 1330.0, -70.0, 28.5),
]
for rid, name, x0, x1, y0, y1 in rooms:
    d['rooms'].append(t({'id': rid, 'name': name, 'area': 'sanctuary', 'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1}))
for a, b, kind, flag in (('a4k04', 'a4k05a', 'vertical', 'act4.k04.anchor'), ('a4k05a', 'a4k05b', 'path', None),
                         ('a4k05b', 'a4k05c', 'vertical', None), ('a4k05c', 'a4k05d', 'vertical', None),
                         ('a4k05d', 'a4k05e', 'path', None), ('a4k05e', 'a4k05f', 'vertical', None),
                         ('a4k05f', 'a4k06', 'vertical', GROUP)):
    link = {'a': a, 'b': b, 'kind': kind}
    if flag: link['requiresFlag'] = flag
    d['links'].append(t(link))

S = lambda x0, x1, top, bottom: g['solids'].append(t({'x0': x0, 'x1': x1, 'top': top, 'bottom': bottom}))
E = d['entries'].append
L = lambda s, x, mood=None: dict({'speaker': s, 'text': x}, **({'mood': mood} if mood else {}))
Dn = lambda kind, text='', mood=None: L('#' + kind, text, mood)


def P(x0, x1, top, art=None, kind='nodule', art_top=.06):
    p = {'x0': x0, 'x1': x1, 'top': top, 'kind': kind}
    if art:
        p['art'] = 'act4/' + art
        p['artTop'] = art_top
    g['platforms'].append(t(p))


def carve(x0, x1, y0, y1, rnd=1.0):
    g['cave']['carves'].append(t({'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1, 'round': rnd}))


def crumble(section, i, x0, x1, top, art='pad_c', solid=False):
    """Owned by the section: falls when the front reaches it."""
    E(t({'type': 'crumble', 'id': f'{section}/{i:02d}', 'x0': x0, 'x1': x1, 'y': top, 'style': 'act4/' + art,
         'h': .06 if art.startswith('pad') else .08, 'final': solid}))


def fragile(fid, x0, x1, top, art='pad_b'):
    """Gives way under his weight (an id without '/'), grows back."""
    E(t({'type': 'crumble', 'id': fid, 'x0': x0, 'x1': x1, 'y': top, 'style': 'act4/' + art, 'h': .06, 'final': True}))


def section(sid, trigger, tw, th, direction, span, front, finish, speed, zoom, kill=0.0, lead=8.0, final=False, chained=True, lines=None):
    E(t({'type': 'collapse_section', 'id': sid, 'group': GROUP, 'x': trigger[0], 'y': trigger[1], 'w': tw, 'amount': int(th),
         'dx': direction[0], 'dy': direction[1], 's0': span[0], 's1': span[1], 'tx': front[0], 'ty': front[1],
         'fx': finish[0], 'fy': finish[1], 'h': speed, 'zoom': zoom, 'kill': kill, 'lead': lead, 'final': final, 'chained': chained,
         'style': 'cyan', 'lines': lines or []}))


def cp(cid, x, y):
    E(t({'type': 'checkpoint', 'id': cid, 'x': x, 'y': y}))


def energy(x, y):
    E(t({'type': 'node_energy', 'id': f'act4.kesc.energy.{x:.0f}.{y:.0f}', 'x': x, 'y': y}))


def pod(section, x, y, period=2.9, rng=15.0):
    E(t({'type': 'spit_pod', 'id': f'act4.kesc.pod.{x:.0f}.{y:.0f}', 'style': section, 'x': x, 'y': y, 'h': period, 'w': rng}))


def falling(section, x, y, period=2.6):
    E(t({'type': 'falling_hazard', 'id': f'act4.kesc.fall.{x:.0f}.{y:.0f}', 'style': section, 'x': x, 'y': y, 'h': period}))


def wave(section, x, y, height, rng, west, period, great=False, hint=None):
    E(t({'type': 'collapse_wave', 'id': f'act4.kesc.wave.{x:.0f}.{y:.0f}', 'style': section, 'x': x, 'y': y, 'h': height, 'w': rng,
         'dx': -1.0 if west else 1.0, 'tx': period, 'final': great, 'label': hint or ''}))


def membrane(mid, x, y, h, period=2.4, rng=9.0, facing='west', hint=None):
    E(t({'type': 'pressure_gate', 'id': mid, 'x': x, 'y': y, 'h': h, 'tx': period, 'ty': rng, 'style': facing, 'label': hint or ''}))


def gate(gid, kind, x, y, h, w):
    g['gates'].append(t({'id': gid, 'kind': kind, 'x': x, 'y': y, 'h': h, 'w': w}))


WAVE_HINT = 'Una onda del derrumbe recorre el pasillo: protégete con la barrera (K) de cara cuando llegue.'
GREAT_HINT = 'Una gran onda atraviesa el santuario: resiste con la barrera (K) de cara o te arrastrará.'

# ================================================================== A · El santuario se rompe (→ ← → ← →)
A_LINES = [
    Dn('music', '0'), Dn('pulse'), Dn('anim', 'kael:clutch_chest'), Dn('pause', '1.2'),
    Dn('closeup', 'Cinematics/ElCiclo/kael_veins', 'right'), Dn('pause', '1.4'), Dn('pulse'),
    Dn('anim', 'kael:kneel_pain'), Dn('closeup', 'expr:dolor', 'right'), Dn('pause', '1.4'), Dn('clear'),
    Dn('reveal'),
    Dn('seize', '2.6:resist_arm'),
    L('Kael', '¡No dejaré que decidas por mí!', 'determinacion'),
    L('Eco de la inyección', 'Cumplir protocolo.'),
    Dn('pulse'), Dn('regain'), Dn('anim', 'kael:-'), Dn('music', '2'),
]
# band 1 (y 35.8): the chamber of the pulse — the column of K04 arrives at its west end
S(938.0, 960.0, 35.8, 32.0)
carve(926.0, 976.2, 32.0, 40.4, 1.2)
cp('act4.cp.kesc_a', 941.0, 35.8)
section('act4.kesc.a1', (944.0, 37.8), 3.0, 6, (1, 0), (32.0, 40.4), (928.0, 36.0), (974.0, 35.8), 3.6, 7.0, chained=False, lines=A_LINES)
for i, (x0, x1, top, art) in enumerate(((960.0, 965.5, 35.8, 'pad_c'), (966.5, 972.0, 35.8, 'pad_a')), 1):
    crumble('act4.kesc.a1', i, x0, x1, top, art)
falling('act4.kesc.a1', 952.0, 40.0, 2.4)
carve(972.0, 976.2, 22.0, 40.4, .4)                              # the floor gives way: down to band 2
# band 2 (y 22) ←
S(942.0, 976.0, 22.0, 18.0)
carve(938.0, 976.2, 22.0, 30.0, 1.0)
section('act4.kesc.a2', (973.0, 23.0), 6.0, 4, (-1, 0), (18.0, 30.0), (980.0, 24.0), (941.5, 22.0), 3.8, 6.6)
crumble('act4.kesc.a2', 1, 952.0, 958.0, 22.0, 'pad_b')
S(952.0, 958.0, 19.4, 18.0)                                      # a shallow dip under the cracked floor (never a trap)
carve(952.0, 958.2, 19.4, 22.2, .3)
falling('act4.kesc.a2', 962.0, 29.6, 2.2)
carve(938.0, 942.2, 8.0, 30.0, .4)
# band 3 (y 8) →
S(938.0, 976.0, 8.0, 4.0)
carve(938.0, 976.2, 8.0, 16.0, 1.0)
cp('act4.cp.kesc_a_mid', 944.0, 8.0)
section('act4.kesc.a3', (941.0, 9.0), 6.0, 4, (1, 0), (4.0, 16.0), (934.0, 10.0), (974.0, 8.0), 4.0, 6.6)
crumble('act4.kesc.a3', 1, 956.0, 961.0, 8.0, 'pad_d')
S(956.0, 961.0, 5.4, 4.0)
carve(956.0, 961.2, 5.4, 8.2, .3)
falling('act4.kesc.a3', 966.0, 15.6, 2.0)
carve(972.0, 976.2, -6.0, 16.0, .4)
# band 4 (y −6) ←
S(942.0, 976.0, -6.0, -10.0)
carve(938.0, 976.2, -6.0, 2.0, 1.0)
section('act4.kesc.a4', (973.0, -5.0), 6.0, 4, (-1, 0), (-10.0, 2.0), (980.0, -4.0), (941.5, -6.0), 4.0, 6.6)
crumble('act4.kesc.a4', 1, 948.0, 953.0, -6.0, 'pad_c')
S(948.0, 953.0, -8.6, -10.0)
carve(948.0, 953.2, -8.6, -5.8, .3)
falling('act4.kesc.a4', 958.0, 1.6, 2.0)
carve(938.0, 942.2, -20.0, 2.0, .4)
# band 5 (y −20) → into B
S(938.0, 1030.0, -20.0, -24.0)
carve(938.0, 1004.2, -20.0, -12.0, 1.0)
section('act4.kesc.a5', (941.0, -19.0), 6.0, 4, (1, 0), (-24.0, -12.0), (932.0, -18.0), (1004.0, -20.0), 4.2, 6.8)
for i, (x0, x1, top, art) in enumerate(((962.0, 967.0, -20.0, 'pad_a'), (980.0, 985.0, -20.0, 'pad_e')), 1):
    crumble('act4.kesc.a5', i, x0, x1, top, art)
    S(x0, x1, -22.6, -24.0)
    carve(x0, x1 + .2, -22.6, -19.8, .3)
falling('act4.kesc.a5', 972.0, -12.4, 1.8)
falling('act4.kesc.a5', 992.0, -12.4, 2.2)
S(1002.0, 1004.0, 18.0, -12.0)                                  # the west wall of the shaft above the band

# ================================================================== B · Ascenso defensivo (↑)
carve(1004.0, 1030.2, -20.0, 18.0, 1.4)
S(1030.0, 1032.0, 6.6, -24.0)                                   # the east wall (the shaft opens at the top onto C)
cp('act4.cp.kesc_b', 1010.0, -20.0)
section('act4.kesc.b', (1017.0, -18.0), 26.0, 4, (0, 1), (1004.0, 1030.0), (1017.0, -30.0), (1025.0, 10.4), 2.3, 7.6, kill=-26.0, lead=6.0)
# platform art is scaled uniformly to the ledge width: the round bud (104 x 100 px) drawn 6-11 u wide became a blurred bulb
# as tall as it was wide, hiding the climb. Wide ledges use the long ledge art (534 px).
# the zigzag ledges overlap or sit 3 u apart: 6 u across and 3.4 up was the very edge of Kael's double jump (~5.6 u of
# flight), with the front rising below
B_LEDGES = [(1020.0, 1029.0, -16.6, 'plat_long'), (1005.0, 1017.0, -13.2, 'plat_long'), (1005.0, 1022.0, -9.8, 'plat_long'),
            (1020.0, 1029.0, -6.4, 'plat_long'), (1005.0, 1017.0, -3.0, 'plat_long'), (1012.0, 1029.0, 0.4, 'plat_long'),
            (1005.0, 1014.0, 3.8, 'plat_long'), (1013.0, 1019.0, 7.2, 'plat_long')]
for x0, x1, top, art in B_LEDGES:
    P(x0, x1, top, art, art_top=.12)
S(1020.0, 1036.0, 10.6, 9.4)                                    # the top of the shaft: the way into the bridges
cp('act4.cp.kesc_b_mid', 1016.0, 0.4)
pod('act4.kesc.b', 1004.8, -6.0, 3.0)
pod('act4.kesc.b', 1029.2, -1.0, 3.2)
pod('act4.kesc.b', 1004.8, 7.0, 2.8)
falling('act4.kesc.b', 1017.0, 17.4, 2.8)

# ================================================================== C · Los puentes que desaparecen (→)
carve(1030.0, 1160.2, -4.0, 19.0, 1.6)
S(1030.0, 1150.0, 0.0, -4.0)                                    # the lower route
S(1148.0, 1160.0, 3.2, -4.0)                                    # where both routes meet
cp('act4.cp.kesc_c', 1033.0, 10.6)
section('act4.kesc.c', (1034.0, 11.6), 3.0, 16, (1, 0), (-4.0, 19.0), (1022.0, 8.0), (1158.0, 3.2), 3.9, 7.4, lead=8.5)
# the upper route: bridges of tissue — some give way under his weight (they grow back), the front takes the others
UP = [(1038.0, 1044.0, 10.6, 'f'), (1046.0, 1052.0, 10.6, 'c'), (1057.0, 1063.0, 11.4, 'f'), (1065.0, 1071.0, 10.6, 'c'),
      (1073.0, 1079.0, 12.2, 's'), (1081.0, 1087.0, 11.4, 'c'), (1089.0, 1095.0, 10.6, 'f'), (1100.0, 1106.0, 10.6, 'c'),
      (1108.0, 1114.0, 10.0, 'f'), (1116.0, 1122.0, 9.4, 'c'), (1124.0, 1130.0, 9.4, 'f'), (1132.0, 1138.0, 8.6, 'c'),
      (1140.0, 1148.0, 7.6, 's')]
ci = 0
for i, (x0, x1, top, kind) in enumerate(UP):
    if kind == 's': P(x0, x1, top, 'plat_long', art_top=.12)
    elif kind == 'f': fragile(f'act4.kesc.c.bridge{i:02d}', x0, x1, top, 'pad_b' if i % 2 else 'pad_d')
    else:
        ci += 1
        crumble('act4.kesc.c', ci, x0, x1, top, 'pad_c' if i % 2 else 'pad_a')
cp('act4.cp.kesc_c_mid', 1076.0, 12.2)
# the lower route: longer, a containment membrane and pods
membrane('act4.kesc.c.membrane', 1094.0, 0.0, 4.6, 2.6, 9.0, 'west', WAVE_HINT)
pod('act4.kesc.c', 1070.0, 18.4, 3.1, 14.0)
pod('act4.kesc.c', 1120.0, 18.4, 2.9, 14.0)
for x0, x1 in ((1052.0, 1056.0), (1110.0, 1114.0)):              # arches of the lower route (stepping stones)
    S(x0, x1, 2.6, 0.0)
energy(1164.0, 3.2)
energy(1167.0, 3.2)

# ================================================================== D · Descenso fracturado (↓)
carve(1160.0, 1192.2, -70.0, 19.0, 1.4)
S(1156.0, 1160.0, -4.0, -72.0)                                  # the west wall below the bridges
S(1192.0, 1194.0, 19.0, -24.0)                                  # the east wall (a side pocket opens at −30)
S(1192.0, 1194.0, -32.0, -60.0)
# the first plate across the top of the shaft (Impacto), the floor around it
S(1160.0, 1174.0, 3.2, 1.0)
S(1177.2, 1192.0, 3.2, 1.0)
gate('act4.kesc.d.plate1', 'fracture', 1175.6, 2.4, .8, 3.2)
cp('act4.cp.kesc_d', 1166.0, 3.2)
section('act4.kesc.d', (1176.0, 4.0), 30.0, 4, (0, -1), (1160.0, 1192.0), (1176.0, 14.0), (1176.0, -69.6), 2.6, 7.8, lead=7.0)
# ledges down, some fall with the front
D_LEDGES = [(1162.0, 1172.0, -6.0, 's'), (1180.0, 1190.0, -13.0, 'c'), (1162.0, 1170.0, -20.0, 's'), (1172.0, 1180.0, -24.0, 'c')]
di = 0
for x0, x1, top, kind in D_LEDGES:
    if kind == 's': P(x0, x1, top, 'plat_long', art_top=.12)
    else:
        di += 1
        crumble('act4.kesc.d', di, x0, x1, top, 'pad_e' if di % 2 else 'pad_b')
pod('act4.kesc.d', 1160.8, -12.0, 3.0)
pod('act4.kesc.d', 1191.2, -18.0, 3.2)
falling('act4.kesc.d', 1176.0, 18.0, 2.4)
# the side pocket (optional): energy and a breath
carve(1192.0, 1210.2, -32.0, -24.0, 1.0)
S(1194.0, 1210.0, -32.0, -36.0)
energy(1200.0, -32.0)
energy(1204.0, -32.0)
# the second plate (Impacto) and the floor at −34
S(1160.0, 1174.0, -34.0, -36.0)
S(1177.2, 1192.0, -34.0, -36.0)
gate('act4.kesc.d.plate2', 'fracture', 1175.6, -34.8, .8, 3.2)
energy(1164.0, -34.0)
energy(1167.0, -34.0)
cp('act4.cp.kesc_d_mid', 1186.0, -34.0)
# below: a current lets him sink slowly to the bottom; ledges that give way
g['currents'].append(t({'id': 'act4.kesc.d.current', 'x0': 1168.0, 'x1': 1184.0, 'y0': -66.0, 'y1': -36.0, 'lift': -3.2, 'descend': -5.0}))   # he sinks under control, faster than the front (2.6)
for i, (x0, x1, top) in enumerate(((1162.0, 1168.0, -44.0), (1184.0, 1190.0, -52.0), (1162.0, 1168.0, -60.0)), 1):
    crumble('act4.kesc.d', 10 + i, x0, x1, top, 'pad_c')
pod('act4.kesc.d', 1191.2, -48.0, 3.0)

# ================================================================== E · Purificación y contención (→)
S(1160.0, 1330.0, -70.0, -74.0)                                 # the bottom of the sanctuary
carve(1192.0, 1300.2, -70.0, -58.0, 1.2)
cp('act4.cp.kesc_e', 1186.0, -70.0)
section('act4.kesc.e', (1196.0, -69.0), 4.0, 8, (1, 0), (-74.0, -58.0), (1184.0, -66.0), (1300.0, -70.0), 2.5, 7.0, lead=8.0)
energy(1198.0, -70.0)
energy(1200.5, -70.0)
gate('act4.kesc.e.crust1', 'cyst', 1207.0, -70.0, 12.0, 1.0)     # Corte purificador
membrane('act4.kesc.e.membrane', 1236.0, -70.0, 12.0, 2.4, 10.0, 'west', WAVE_HINT)
cp('act4.cp.kesc_e_mid', 1242.0, -70.0)
energy(1246.0, -70.0)
energy(1248.5, -70.0)
gate('act4.kesc.e.crust2', 'cyst', 1256.0, -70.0, 12.0, 1.0)
pod('act4.kesc.e', 1262.0, -58.6, 2.8, 14.0)
for i, (x0, x1) in enumerate(((1266.0, 1271.0), (1273.0, 1278.0)), 1):  # cracked floor over a shallow dip
    crumble('act4.kesc.e', i, x0, x1, -70.0, 'pad_d')
    S(x0, x1, -72.6, -74.0)
    carve(x0, x1 + .2, -72.6, -69.8, .3)
wave('act4.kesc.e', 1296.0, -70.0, 4.4, 20.0, True, 3.4, hint=WAVE_HINT)
energy(1284.0, -70.0)
energy(1286.5, -70.0)
gate('act4.kesc.e.anchor', 'anchor', 1291.0, -70.0, 1.2, .8)     # Impacto: wakes the column of the east shaft
g['movers'].append(t({'id': 'act4.kesc.e.column', 'x0': 1301.0, 'y0': -70.0, 'x1': 1301.0, 'y1': -40.0, 'w': 4.0, 'speed': 3.0,
                      'pause': 1.4, 'requiresFlag': 'act4.kesc.e.anchor', 'noLever': True, 'ride': True, 'label': 'La columna de contención'}))

# ================================================================== F · La última contención
# F1 ↑ the east shaft: the great wave, then a current up
carve(1300.0, 1330.2, -70.0, 28.5, 1.4)
S(1330.0, 1332.0, 28.5, -74.0)
P(1306.0, 1315.0, -40.0, 'plat_long', art_top=.12)
P(1317.0, 1328.0, -36.6, 'plat_long', art_top=.12)
cp('act4.cp.kesc_f', 1310.0, -40.0)
section('act4.kesc.f1', (1310.0, -39.0), 4.0, 6, (0, 1), (1300.0, 1330.0), (1315.0, -52.0), (1310.0, 21.8), 2.6, 8.2, lead=8.0)
wave('act4.kesc.f1', 1329.0, -40.0, 7.0, 30.0, True, 5.2, great=True, hint=GREAT_HINT)
g['currents'].append(t({'id': 'act4.kesc.f.current', 'x0': 1318.0, 'x1': 1328.0, 'y0': -36.0, 'y1': 25.0, 'lift': 7.2, 'descend': -1.6}))
pod('act4.kesc.f1', 1300.8, -14.0, 3.0)
pod('act4.kesc.f1', 1300.8, 8.0, 3.0)
falling('act4.kesc.f1', 1312.0, 27.6, 2.6)
P(1303.0, 1316.0, -6.0, 'plat_long', art_top=.12)              # a breath on the way up (out of the current, 2 u from it:
                                                                # a plain jump takes him back in)
# the top of the shaft: the current lifts him to y 25 at x 1318–1328, the band of F2 starts at x 1300 — the landing in
# between was missing (18 u of nothing: no jump or dash crosses it). The front of f1 already stops at y 21.8 under it.
S(1300.0, 1316.6, 22.0, 19.0)
# F2 ← the long band (y 22) back west under Cero's world, to the shaft of K06
# the floor of the band, cut by gaps: open ones need a dash, covered ones give way under him (a dip, never a trap)
GAPS = [(1270.0, 1276.0, 'open'), (1232.0, 1238.0, 'fragile'), (1196.0, 1202.0, 'open'), (1120.0, 1126.0, 'fragile'), (1060.0, 1066.0, 'open')]
edge = 1300.0
for x0, x1, kind in GAPS:
    S(x1, edge, 22.0, 19.0)
    S(x0, x1, 19.4, 19.0)
    carve(x0, x1 + .2, 19.4, 22.2, .3)
    if kind == 'fragile': fragile(f'act4.kesc.f2.gap{int(x0)}', x0, x1, 22.0, 'pad_d')
    edge = x0
S(990.0, edge, 22.0, 19.0)
carve(982.0, 1300.2, 22.0, 28.5, 1.2)
cp('act4.cp.kesc_f2', 1294.0, 22.0)
section('act4.kesc.f2', (1296.0, 23.0), 4.0, 5, (-1, 0), (19.0, 28.5), (1306.0, 24.0), (992.0, 22.0), 4.3, 7.0, lead=9.0)
# the way behind falls: pieces of the floor the front takes
for i, (x0, x1) in enumerate(((1282.0, 1288.0), (1214.0, 1220.0), (1100.0, 1106.0), (1012.0, 1018.0)), 1):
    crumble('act4.kesc.f2', i, x0, x1, 22.0, 'pad_a' if i % 2 else 'pad_e')
for x0, x1, top in ((1252.0, 1255.0, 24.6), (1150.0, 1153.0, 24.8), (1086.0, 1089.0, 24.6)):
    S(x0, x1, top, 22.0)                                        # ribs of tissue to jump over
pod('act4.kesc.f2', 1258.0, 28.2, 2.6, 13.0)
pod('act4.kesc.f2', 1166.0, 28.2, 2.6, 13.0)
pod('act4.kesc.f2', 1076.0, 28.2, 2.4, 13.0)
energy(1186.0, 22.0)
energy(1188.5, 22.0)
gate('act4.kesc.f2.crust', 'cyst', 1180.0, 22.0, 6.5, 1.0)
wave('act4.kesc.f2', 1102.0, 22.0, 4.2, 18.0, False, 3.2)       # waves come at him from the west
membrane('act4.kesc.f2.membrane', 1036.0, 22.0, 6.5, 2.2, 9.0, 'east')
falling('act4.kesc.f2', 1140.0, 28.2, 2.0)
falling('act4.kesc.f2', 1010.0, 28.2, 2.2)
cp('act4.cp.kesc_f2_mid', 1144.0, 22.0)
# F3 ↑ the anchor wakes the column into K06; the conduit collapses behind
energy(1000.0, 22.0)
energy(1002.5, 22.0)
gate('act4.kesc.f3.anchor', 'anchor', 995.0, 22.0, 1.2, .8)
S(976.0, 982.0, 40.4, 19.0)                                     # between the chamber of A and the shaft of K06
S(982.0, 990.0, 22.0, 19.0)                                     # the floor under the column (never a dip it cannot reach)
carve(982.0, 990.2, 22.0, 38.2, .6)
g['movers'].append(t({'id': 'act4.kesc.f3.column', 'x0': 983.0, 'y0': 22.0, 'x1': 983.0, 'y1': F, 'w': 6.0, 'speed': 3.2,
                      'pause': 2.6, 'requiresFlag': 'act4.kesc.f3.anchor', 'noLever': True, 'ride': True, 'label': 'La última columna'}))
section('act4.kesc.f3', (986.0, 23.0), 8.0, 4, (0, 1), (982.0, 990.0), (986.0, 8.0), (986.0, 37.7), 2.8, 7.6, final=True, lead=5.0)

# ------------------------------------------------------------------ dressing: the sanctuary breaking apart around him
Dec = g['decor'].append
V = 'act4/'


def piece(style, x, y, h, flip=1, order=-8, color='#FFFFFF', rot=0.0):
    Dec(t({'type': 'piece', 'style': style if '/' in style else V + style, 'x': x, 'y': y, 'h': h, 'order': order, 'scale': flip,
           'color': color, 'rot': rot}))


def light(x, y, w, color, speed=.35, scale=.8):
    Dec(t({'type': 'light', 'x': x, 'y': y, 'w': w, 'scale': scale, 'color': color, 'speed': speed}))


for style, x, y, h, par in (('bg_3', 956.0, 8.0, 18.0, .45), ('bg_6', 1017.0, -2.0, 16.0, .45), ('bg_1', 1096.0, 8.0, 14.0, .45),
                            ('bg_4', 1176.0, -32.0, 22.0, .45), ('bg_5', 1246.0, -64.0, 10.0, .45), ('bg_6', 1315.0, -18.0, 20.0, .45),
                            ('bg_3', 1150.0, 25.0, 6.0, .45)):
    Dec(t({'type': 'landmark', 'style': V + style, 'x': x, 'y': y, 'h': h, 'scale': par, 'order': -80, 'color': '#A8909CB0'}))
piece('heart_core', 958.0, 40.4 - 3.0, 3.0, 1, -40, '#E0B8C8')
for x, y, h, flip in ((950.0, 22.0, 3.6, 1), (964.0, 8.0, 3.4, -1), (954.0, -6.0, 3.2, 1), (990.0, -20.0, 4.0, -1)):
    piece('arch_mid', x, y, h, flip, -14, '#E8D8E0')
for x, y, h in ((1006.0, -20.0, 30.0), (1028.0, -20.0, 30.0)):
    piece('wall_column_a', x, y, h, 1 if x < 1017 else -1, -14, '#E8C8D0')
for x in (1048.0, 1070.0, 1092.0, 1114.0, 1136.0):
    piece('arch_vein_b', x, 0.0, 6.6, 1 if int(x) % 2 else -1, -14, '#E8C8D0')
piece('vessel_a', 1176.0, 19.0 - 1.6, 1.6, 1, -10)
piece('valve_great', 1291.0, -70.0, 3.0, 1, -12, '#D8F4F4')
piece('pillar_b', 1304.0, -70.0, 30.0, 1, -16, '#E8C8D0')
for x in (1260.0, 1200.0, 1140.0, 1080.0, 1020.0):
    piece('arch_great', x, 22.0, 6.2, 1 if int(x) % 40 else -1, -16, '#E0C8D0')
piece('glow_sprouts', 1000.0, 22.0, .7, 1, -4)
for x, y, w, color, speed in ((950.0, 36.0, 18, '#D87893', .3), (958.0, 26.0, 10, '#64DDD7', .5), (958.0, 12.0, 12, '#D87893', .3),
                              (958.0, -2.0, 10, '#64DDD7', .5), (970.0, -16.0, 16, '#D87893', .3), (1017.0, -4.0, 14, '#64DDD7', .45),
                              (1017.0, 10.0, 10, '#D87893', .3), (1090.0, 12.0, 26, '#D87893', .3), (1094.0, 2.0, 6, '#64DDD7', .55),
                              (1176.0, -12.0, 14, '#64DDD7', .45), (1176.0, -46.0, 12, '#64DDD7', .5), (1230.0, -64.0, 18, '#64DDD7', .45),
                              (1291.0, -66.0, 5, '#64DDD7', .6), (1315.0, -20.0, 16, '#64DDD7', .45), (1315.0, 10.0, 12, '#D87893', .3),
                              (1200.0, 26.0, 20, '#D87893', .3), (1100.0, 26.0, 18, '#64DDD7', .4), (1000.0, 26.0, 10, '#E8FFFF', .25)):
    light(x, y, w, color, speed)
for x, y, w, h, color in ((958, 10, 40, 40, '#FFD8E0'), (1017, -2, 24, 34, '#D8FFFF'), (1095, 8, 120, 18, '#FFD8E0'),
                          (1176, -30, 30, 70, '#D8FFFF'), (1246, -64, 100, 10, '#D8FFFF'), (1315, -20, 28, 90, '#D8FFFF'),
                          (1145, 25, 300, 6, '#FFD8E0')):
    Dec(t({'type': 'motes', 'x': x, 'y': y, 'w': w, 'h': h, 'count': 18, 'color': color, 'order': -3}))

# the cave field grid keeps the lattice it had before this route grew the map down to y -80
# (CaveTerrain2D anchorX/anchorY): rock edges of Acts I-III must not move by a fraction of a cell
d['geometry']['cave']['anchorX'] = -76.1
d['geometry']['cave']['anchorY'] = -77.05
open(path, 'w', encoding='utf-8', newline='\n').write(json.dumps(d, indent=1, ensure_ascii=False))
print('act4 escape of Kael authored:', len(rooms), 'rooms')
