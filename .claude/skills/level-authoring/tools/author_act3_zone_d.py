"""Acto III — Ciudad de Carne, increment 4: Umbral de los Registros (C18–C21). Run after author_act3_zone_c.py.
Idempotent: elements tagged "_src": "act3d" are removed before re-adding.
Design: 09_docs/acto_3/INNER_ABYSS_Acto_III_Guion_Mapa_Claude.md §2, §5 escenas 15–18, §7 (Guardián del Umbral).
  C18 Conducto de las Tres Llaves 11.6–62 (x 480–506) — three seals, one per new ability: an anchor on the floor (Kael's
      Impacto), a fragile membrane half-way up (Cero's Ruptura), a valve on a ledge only a triple jump reaches; the twin
      Sincronía sphincter at the threshold level opens when all three are done (escena 15). Entered from C16 and C17
      (below), from the archive corridor (39.8) and from the high corridor of the tower (60) — every lab route converges.
  C19 Antecámara del Umbral floor 39.8 (x 506–520) — sanctuary, pre-boss checkpoint, the last quiet talk (escena 16)
  C20 Arena del Guardián     floor 39.8 (x 520–548) — the Guardián del Umbral; stable floor, two modest side ledges
  C21 Registros del Origen   floor 31.8 (x 548–574) — the truth (escena 18), locked until the Guardian falls; a tunnel
      under the arena returns to the antechamber once its valve is turned (post-boss shortcut C21↔C19)
usage: python author_act3_zone_d.py <path to SC_Act1_Prototype.json>"""
import json, sys

path = sys.argv[1]
d = json.loads(open(path, encoding='utf-8').read())
g = d['geometry']
TAG = 'act3d'
F18, FT, F19, F21 = 11.6, 39.8, 39.8, 31.8
BOSS = 'act3.boss.threshold_guardian'
ARENA0, ARENA1 = 520.4, 547.6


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


def drop_solid(src, x0, x1, top, bottom):
    before = len(g['solids'])
    g['solids'] = [s for s in g['solids'] if not (s.get('_src') == src and abs(s['x0'] - x0) < .01 and abs(s['x1'] - x1) < .01
                                                   and abs(s['top'] - top) < .01 and abs(s['bottom'] - bottom) < .01)]
    assert len(g['solids']) == before - 1, ('missing solid', src, x0, x1, top, bottom)


# ------------------------------------------------------------------ open the labs towards the threshold
drop_solid('act3c', 480.0, 482.0, 37.8, 9.6)       # C16/C17 east wall → openings into C18
drop_solid('act3c', 462.0, 464.0, 48.0, 37.8)      # archive east wall → the archive corridor
drop_solid('act3c', 432.0, 434.0, 68.0, 46.0)      # tower east wall → the high corridor
d['entries'] = [e for e in d['entries'] if e.get('id') not in ('act3.block.c18', 'act3.block.c18b')]
for a in d['areas']:
    if a['id'] == 'act3.area.labs':
        a['maxX'] = 480.0
d['areas'].append(t({'id': 'act3.area.threshold', 'name': 'Umbral de los Registros', 'minX': 480.0, 'maxX': 600.0,
                     'color': '#B79CEA', 'rockTint': '#EEE8FF', 'terrain': 'act3', 'backdropMix': 0.75, 'tendrils': '#8361B6'}))
for s in d['sectors']:
    if s['id'] == 'act3.sector.city':
        s['x'], s['y'], s['w'], s['h'] = 306, 7, 270, 63

# ------------------------------------------------------------------ rooms and links
rooms = [
    ('a3c18', 'C18 · Conducto de las Tres Llaves', 480.0, 506.0, 11.0, 62.0),
    ('a3c19', 'C19 · Antecámara del Umbral', 506.0, 520.0, 31.2, 46.0),
    ('a3c20', 'C20 · Arena del Guardián', 520.0, 548.0, 31.2, 50.0),
    ('a3c21', 'C21 · Registros del Origen', 548.0, 574.0, 31.2, 46.0),
]
for rid, name, x0, x1, y0, y1 in rooms:
    d['rooms'].append(t({'id': rid, 'name': name, 'area': 'city', 'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1}))
for a, b, kind, flag in (('a3c16', 'a3c18', 'path', None), ('a3c17', 'a3c18', 'path', None), ('a3c14', 'a3c18', 'path', None),
                         ('a3c15', 'a3c18', 'path', None), ('a3c18', 'a3c19', 'path', 'act3.gate.threshold'),
                         ('a3c19', 'a3c20', 'path', None), ('a3c20', 'a3c21', 'path', BOSS), ('a3c21', 'a3c19', 'shortcut', 'act3.valve.records')):
    link = {'a': a, 'b': b, 'kind': kind}
    if flag: link['requiresFlag'] = flag
    d['links'].append(t(link))

# ------------------------------------------------------------------ tissue
S = lambda x0, x1, top, bottom: g['solids'].append(t({'x0': x0, 'x1': x1, 'top': top, 'bottom': bottom}))
P = lambda x0, x1, top, kind: g['platforms'].append(t({'x0': x0, 'x1': x1, 'top': top, 'kind': kind}))
# C18: walls with the four ways in, floor, vault
S(480.0, 482.0, 37.8, 25.6)        # west wall between the C17 and archive-corridor openings
S(480.0, 482.0, 21.6, 15.6)        # west wall between the C16 and C17 openings
S(480.0, 506.0, F18, 7.6)          # C18 floor
S(480.0, 482.0, 59.0, 46.0)        # west wall between the archive corridor and the high corridor
S(504.0, 506.0, FT, F18)           # east wall below the threshold
S(504.0, 506.0, 64.0, 44.8)        # east wall above the threshold
S(480.0, 506.0, 66.0, 64.0)        # C18 vault
# the archive corridor (C14 → C18 at 39.8) and the high corridor (C15 → C18 at 60)
S(462.0, 464.0, 48.0, 44.0)        # archive east wall above the corridor
S(462.0, 482.0, FT, 37.8)          # corridor floor (over the vault of C17)
S(464.0, 482.0, 46.0, 44.0)        # corridor ceiling
S(432.0, 434.0, 68.0, 63.2)        # tower east wall above the high corridor
S(432.0, 434.0, 60.0, 46.0)        # tower east wall below it
S(434.0, 482.0, 60.0, 59.0)        # high corridor floor
S(434.0, 482.0, 64.0, 63.2)        # high corridor ceiling
# C18 inside: entrance ledges and a climbing structure
S(482.0, 487.0, 21.6, 20.8)        # C17 entrance ledge
S(482.0, 488.0, FT, 39.0)          # archive-corridor ledge
S(494.0, 504.0, FT, 39.0)          # threshold ledge (east, in front of the twin sphincter)
P(489.0, 493.0, FT, 'membrane')    # between the two ledges
S(482.0, 490.0, 31.8, 31.0)        # fragile-seal ledge
S(482.0, 484.6, 34.2, 33.8)        # roof of the fragile niche (the membrane seals only the niche)
# the high seal ledge: only a triple jump from 46.0 reaches it. One-way (QA 2026-12-09): as a solid slab right over the
# nodule at 46.0 it stopped every jump from below with the protagonist's head — the seal could not be reached
P(484.0, 490.0, 52.6, 'nodule')
for x0, x1, top, kind in ((497.0, 500.0, 13.8, 'nodule'), (493.0, 496.0, 15.8, 'membrane'), (488.0, 491.0, 17.8, 'nodule'),
                          (483.6, 486.4, 19.8, 'membrane'), (489.0, 492.0, 23.8, 'nodule'), (494.0, 497.0, 25.8, 'membrane'),
                          (499.0, 502.0, 27.8, 'nodule'), (495.0, 498.0, 29.8, 'membrane'), (491.0, 494.0, 31.8, 'nodule'),
                          (496.0, 499.0, 33.8, 'membrane'), (499.4, 502.4, 35.8, 'nodule'), (498.0, 501.0, 41.8, 'nodule'),
                          (493.0, 496.0, 43.8, 'membrane'), (487.0, 490.0, 46.0, 'nodule')):
    P(x0, x1, top, kind)
# a step halfway up to the seal ledge (playtest 2026-12-10: the single 6.6 u climb from 46.0 needed three perfectly held
# jumps; players fell short). Two short climbs now: 46.0 -> 49.3 -> 52.6. The triple jump is already needed to get here.
P(491.6, 494.4, 49.3, 'nodule')
G = g['gates'].append
G(t({'id': 'act3.seal.anchor', 'kind': 'anchor', 'x': 492.6, 'y': F18, 'h': 1.2, 'w': 0.8}))
G(t({'id': 'act3.seal.fragile', 'kind': 'fragile', 'x': 483.2, 'y': 31.8, 'h': 2.0, 'w': 1.0}))
G(t({'id': 'act3.gate.threshold', 'kind': 'sync', 'x': 504.9, 'y': FT, 'h': 4.8, 'w': 1.2,
     'requires': 'act3.seal.anchor&act3.seal.fragile&act3.seal.high',
     'hint': 'Tres sellos laten bajo el Umbral: el anclaje del fondo (Impacto), la membrana frágil (Ruptura) y la válvula alta (triple salto). Luego, juntos.'}))
g['valves'].append(t({'id': 'act3.seal.high', 'x': 487.6, 'y': 52.6, 'label': 'Liberar el sello alto',
                      'message': 'El sello alto se libera. Un latido baja por el conducto.'}))
# C19 / C20 / C21 and the tunnel under them
S(504.0, 512.0, F19, 35.4)         # antechamber floor (west of the tunnel hole)
S(514.4, 548.0, F19, 35.4)         # antechamber and arena floor
S(504.0, 520.0, 48.0, 46.0)        # antechamber vault
S(506.0, 550.0, 52.0, 50.0)        # arena vault
P(521.4, 524.4, 42.8, 'nodule')    # arena side ledges (modest)
P(543.6, 546.6, 42.8, 'nodule')
for top in (33.8, 35.8, 37.6):
    P(512.2, 514.2, top, 'membrane')  # the tunnel climbs into the antechamber
P(512.0, 514.4, F19, 'membrane')   # … through a membrane in its floor (walkable: nobody falls in on the way to the arena)
S(504.0, 574.0, F21, 27.8)         # tunnel and records floor
S(548.0, 554.0, F19, 35.4)         # the corridor behind the arena's exit door
for x0, x1, top in ((554.4, 556.6, 37.6), (556.8, 559.0, 35.4), (559.2, 561.4, 33.4)):
    P(x0, x1, top, 'nodule')       # down into the records
S(550.0, 574.0, 48.0, 46.0)        # records vault
S(572.0, 574.0, 46.0, F21)         # records east wall (C22 lies beyond: next increment)
g['doors'].append(t({'id': 'act3.door.records', 'x': 548.6, 'y': F19, 'w': 1.2, 'h': 4.6, 'flags': [BOSS],
                     'label': 'La puerta de los Registros: el Guardián la sostiene cerrada.',
                     'openMessage': 'La puerta de los Registros del Origen se abre.'}))
g['doors'].append(t({'id': 'act3.door.records_shortcut', 'x': 517.6, 'y': F21, 'w': 1.0, 'h': 3.4, 'flags': ['act3.valve.records'],
                     'label': 'Una compuerta de los Registros. Se abre desde el otro lado.',
                     'openMessage': 'La compuerta se abre: atajo entre los Registros y la Antecámara.'}))
g['valves'].append(t({'id': 'act3.valve.records', 'x': 556.0, 'y': F21, 'label': 'Abrir la compuerta del túnel',
                      'message': 'El túnel bajo la arena queda abierto hacia la Antecámara.'}))
for x0, x1, y0, y1, rnd in ((482.0, 504.2, 11.8, 64.0, 2.4), (462.0, 482.2, 40.0, 44.0, 1.0), (434.0, 482.2, 60.2, 63.2, 1.0),
                            (506.0, 520.2, 40.0, 46.0, 1.6), (520.0, 548.2, 40.0, 50.0, 2.4), (506.0, 574.2, 32.0, 35.4, 1.0),
                            (548.0, 572.2, 32.0, 46.0, 2.2)):
    g['cave']['carves'].append(t({'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1, 'round': rnd}))

# ------------------------------------------------------------------ entries
E = d['entries'].append
L = lambda s, x: {'speaker': s, 'text': x}
E(t({'type': 'checkpoint', 'id': 'act3.cp.keys_floor', 'x': 500.6, 'y': F18}))
E(t({'type': 'checkpoint', 'id': 'act3.cp.keys_threshold', 'x': 501.0, 'y': FT}))
E(t({'type': 'sanctuary', 'id': 'act3.sanctuary.threshold', 'label': 'Antecámara del Umbral', 'x': 509.0, 'y': F19, 'style': 'shrine_petals'}))
E(t({'type': 'checkpoint', 'id': 'act3.cp.guardian', 'x': 518.0, 'y': F19}))     # pre-boss checkpoint
E(t({'type': 'checkpoint', 'id': 'act3.cp.records', 'x': 566.0, 'y': F21}))
E(t({'type': 'mutagen', 'id': 'act3.mutagen.high_corridor', 'x': 458.0, 'y': 60.6, 'amount': 2}))
E(t({'type': 'capacity_health', 'id': 'act3.capacity.keys', 'x': 486.0, 'y': 53.2}))
E(t({'type': 'threshold_guardian', 'id': BOSS, 'label': 'Guardián del Umbral', 'x': 538.0, 'y': F19, 'x0': ARENA0, 'x1': ARENA1, 'amount': 5}))
E(t({'type': 'blocked', 'id': 'act3.block.c22', 'label': 'C22 · Calle del Eco', 'x': 573.0, 'y': 32.6}))
N = d['enemies'].append
N(t({'kind': 'fragment', 'profile': 'a3_fragment', 'x': 489.0, 'y': F18, 'health': 4, 'zone': 2.0}))
N(t({'kind': 'parasite', 'x': 495.0, 'y': 49.0, 'zone': 2.4, 'health': 3}))
N(t({'kind': 'fragment', 'profile': 'a3_blade', 'variant': 'agile', 'x': 450.0, 'y': 60.0, 'health': 5, 'zone': 2.6}))

# ------------------------------------------------------------------ scenes 15, 16, 18
D = d['dialogues'].append
D(t({'id': 'A3_ThreeSealsOpen', 'x': 507.2, 'y': 41.6, 'w': 1.6, 'h': 3.4, 'autosave': True, 'requiresFlag': 'act3.gate.threshold', 'lines': [
    L('Cero', 'Tres sellos... y los abrimos juntos.'), L('Kael', 'El umbral está detrás. Lo que haya, lo veremos los dos.')]}))
D(t({'id': 'A3_PreBossTalkSeen', 'x': 513.2, 'y': 41.6, 'w': 1.6, 'h': 3.4, 'lines': [
    L('Cero', 'Tengo miedo de lo que vamos a encontrar.'), L('Kael', 'No tendrás que averiguarlo solo.'),
    L('Cero', '¿Lo prometes?'), L('Kael', 'Te prometo que escucharé la verdad contigo.')]}))
D(t({'id': 'A3_OriginRevealed', 'x': 566.4, 'y': 33.6, 'w': 1.6, 'h': 3.4, 'autosave': True, 'requiresFlag': 'A3_GuardianDefeated', 'lines': [
    L('Registro', '«Proyecto C-0. Agente sintético autoconsciente.»'),
    L('Registro', '«Capacidad de infiltración: confirmada. Respuesta del huésped: defensiva.»'),
    L('Registro', '«Ensayo de neutralización: no concluyente.»'),
    L('Cero', 'No... Yo quería curarlo.'), L('Kael', 'Cero, escúchame.'),
    L('Cero', 'Soy aquello contra lo que has luchado toda tu vida.'), L('Kael', 'No elegiste cómo te crearon.'),
    L('Cero', 'Pero lo que he hecho... sí ocurrió.'), L('Kael', 'Y todavía podemos impedir que siga ocurriendo.')]}))
d['objectives'].append(t({'id': 'act3.obj.seals', 'text': 'Libera los tres sellos del Conducto y abrid el Umbral', 'x': 504.9, 'y': FT,
                          'doneFlag': 'act3.gate.threshold', 'requires': 'A3_ArchiveFragmentsRead'}))
d['objectives'].append(t({'id': 'act3.obj.guardian', 'text': 'Supera al Guardián del Umbral', 'x': 534.0, 'y': F19,
                          'doneFlag': 'A3_GuardianDefeated', 'requires': 'act3.gate.threshold'}))
d['objectives'].append(t({'id': 'act3.obj.records', 'text': 'Lee los Registros del Origen', 'x': 566.4, 'y': F21,
                          'doneFlag': 'A3_OriginRevealed', 'requires': 'A3_GuardianDefeated'}))

# ------------------------------------------------------------------ dressing: violet threshold, a duel hall, the records
Dec = g['decor'].append
A3 = 'act3/'
for x, y, style, h, flip, order in ((499.0, F18, 'capsule_tall', 1.7, 1, -8), (486.0, 31.8, 'lamp_violet', 1.5, 1, -8),
                                    (501.6, FT, 'lamp_violet', 1.8, -1, -8), (485.0, 52.6, 'crystal_cluster', 1.1, 1, -4),
                                    (472.0, FT, 'lamp_violet', 1.5, 1, -8), (446.0, 60.0, 'capsules', 1.3, 1, -8), (470.0, 60.0, 'lamp_violet', 1.5, -1, -8),
                                    (507.6, F19, 'lamp_violet', 1.7, 1, -8), (519.2, F19, 'window_lab', 3.0, 1, -18),
                                    (522.8, 42.8, 'lamp_violet', 1.5, 1, -8), (545.2, 42.8, 'lamp_violet', 1.5, -1, -8),
                                    (534.0, F19, 'window_lab', 5.4, 1, -30), (571.0, F21, 'capsule_tall', 2.0, -1, -8),
                                    (552.0, F21, 'capsules', 1.4, 1, -8), (533.0, 33.6, 'lamp_mushroom', 1.3, 1, -8)):
    Dec(t({'type': 'piece', 'style': A3 + style, 'x': x, 'y': y, 'h': h, 'order': order, 'scale': flip, 'color': '#FFFFFF'}))
# C21: the records — cold surgical screens (the lab windows tinted blue), capsules of human design, archive light
for x, y, style, h, flip, order, col in ((560.4, F21, 'window_lab', 3.6, 1, -14, '#9FE6FF'), (565.0, F21, 'window_lab', 4.6, -1, -16, '#B8F2FF'),
                                         (569.4, F21, 'window_lab', 3.4, 1, -14, '#9FE6FF'), (563.0, F21, 'capsule_tall', 2.2, 1, -8, '#E0FFFF'),
                                         (557.6, F21, 'crystal_cluster', 1.1, -1, -4, '#E8FFFF')):
    Dec(t({'type': 'piece', 'style': A3 + style, 'x': x, 'y': y, 'h': h, 'order': order, 'scale': flip, 'color': col}))
for x, y, w, color, speed in ((565.0, 35.0, 10, '#63D3D6', .25), (565.0, 39.5, 14, '#9FE6FF', .2), (560.4, 33.4, 4, '#63D3D6', .6)):
    Dec(t({'type': 'light', 'x': x, 'y': y, 'w': w, 'scale': .9, 'color': color, 'speed': speed}))
Dec(t({'type': 'motes', 'x': 563, 'y': 36, 'w': 16, 'h': 7, 'count': 22, 'color': '#C8F8FF', 'order': -3}))
for x, top, bottom in ((497.4, 26.0, 13.8), (499.6, 26.0, 13.8), (493.4, 30.0, 15.8), (495.6, 30.0, 15.8), (488.4, 30.0, 17.8),
                       (490.6, 30.0, 17.8), (489.4, 38.6, 23.8), (491.6, 38.6, 23.8), (494.4, 38.6, 25.8), (496.6, 38.6, 25.8),
                       (499.4, 38.6, 27.8), (501.6, 38.6, 27.8), (498.4, 50.0, 41.8), (500.6, 50.0, 41.8), (493.4, 50.0, 43.8),
                       (495.6, 50.0, 43.8), (487.4, 51.0, 46.0), (489.6, 51.0, 46.0), (521.8, 50.0, 42.8), (524.0, 50.0, 42.8),
                       (544.0, 50.0, 42.8), (546.2, 50.0, 42.8)):
    Dec(t({'type': 'cord', 'x': x, 'y': top, 'h': top - bottom + .25, 'w': .3, 'order': -7, 'speed': 1.0, 'color': '#9C7CC8'}))
for x, y, w, color, speed in ((493.0, 20.0, 14, '#8361B6', .4), (493.0, 44.0, 16, '#B79CEA', .4), (487.6, 55.0, 4, '#63D3D6', .7),
                              (513.0, 43.0, 10, '#E8B98C', .35), (534.0, 45.0, 24, '#DB6D87', .35),
                              (458.0, 61.6, 30, '#8361B6', .4), (472.0, 42.0, 16, '#8361B6', .4)):
    Dec(t({'type': 'light', 'x': x, 'y': y, 'w': w, 'scale': .8, 'color': color, 'speed': speed}))
for x, y, w, h, color in ((493, 36, 22, 48, '#E0D0FF'), (534, 44, 26, 8, '#FFD0E0'), (561, 37, 22, 10, '#C8F8FF'), (458, 61.6, 46, 3, '#D8C8FF')):
    Dec(t({'type': 'motes', 'x': x, 'y': y, 'w': w, 'h': h, 'count': 18, 'color': color, 'order': -3}))

open(path, 'w', encoding='utf-8', newline='\n').write(json.dumps(d, indent=1, ensure_ascii=False))
print('act3 zone D authored:', len(rooms), 'rooms')
