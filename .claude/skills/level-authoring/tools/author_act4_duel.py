"""Acto IV — Santuario del Pulso, increment 6: B01, the Cámara de las Espadas Hermanas (the final duel). Run after author_act4_kael.py.
Idempotent: elements tagged "_src": "act4d" are removed before re-adding.
Design: 09_docs/Acto_4/INNER_ABYSS_Acto_IV_Guion_Completo.md §3.4 (B01), §7 (the duel, two phases in both routes), IV-C07,
IV-K07, F01–F03. A stable floor, no platform traps, two entrances (C06 from the ledge above, K06 at floor level), a seal
behind once the duel starts, the vast heart pulsing behind the play plane (ambient presence — never a boss with health).
usage: python author_act4_duel.py <path to SC_Act1_Prototype.json>"""
import json, sys

path = sys.argv[1]
d = json.loads(open(path, encoding='utf-8').read())
g = d['geometry']
TAG = 'act4d'
F = 37.8
X0, X1 = 1006.0, 1040.0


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

# ------------------------------------------------------------------ open C06 and K06 into the arena
near = lambda a, b: abs(a - b) < .01
g['solids'] = [s for s in g['solids'] if not (
    (s.get('_src') == 'act4c' and near(s['x0'], 1004) and near(s['x1'], 1006) and near(s['top'], 58) and near(s['bottom'], 46)) or
    (s.get('_src') == 'act4k' and near(s['x0'], 1004) and near(s['x1'], 1006) and near(s['top'], 46) and near(s['bottom'], F)))]
d['entries'] = [e for e in d['entries'] if e.get('id') not in ('act4.block.b01_cero', 'act4.block.b01_kael')]
for s in d['sectors']:
    if s['id'] == 'act4.sector.sanctuary': s['w'] = max(s['w'], 390)

d['rooms'].append(t({'id': 'a4b01', 'name': 'B01 · Cámara de las Espadas Hermanas', 'area': 'sanctuary', 'x0': 1004.0, 'x1': X1, 'y0': 37.2, 'y1': 60.0}))
for a, b, flag in (('a4c06', 'a4b01', 'act4.chase.green'), ('a4k06', 'a4b01', 'act4.chase.cyan')):
    d['links'].append(t({'a': a, 'b': b, 'kind': 'path', 'requiresFlag': flag}))

S = lambda x0, x1, top, bottom: g['solids'].append(t({'x0': x0, 'x1': x1, 'top': top, 'bottom': bottom}))
S(1004.0, X1, F, 33.8)               # the stable floor of the duel
S(X1, X1 + 2.0, 62.0, 33.8)
S(1004.0, X1 + 2.0, 62.0, 60.0)
g['cave']['carves'].append(t({'x0': 1004.0, 'x1': X1 + .2, 'y0': 38.0, 'y1': 60.0, 'round': 2.5}))

L = lambda s, x, mood=None: dict({'speaker': s, 'text': x}, **({'mood': mood} if mood else {}))
D = lambda kind, text='', mood=None: L('#' + kind, text, mood)        # a direction for CinematicScript2D
d['entries'].append(t({'type': 'final_duel', 'id': 'act4.duel', 'x0': X0, 'x1': X1, 'y': F, 'lines': [
    L('##cero', ''),                             # IV-C07 «El amigo frente a mí» — the rival is Kael
    D('music', '0'), D('pause', '1.6'),          # two distant silhouettes; silence
    L('Cero', 'Kael, mírame. Soy yo.'),
    D('pause', '1.1'),
    L('Kael', 'Te... veo.', 'agotamiento'),
    D('anim', 'kael:offer_hand'),                # the hand tries to repeat the gesture of the Act I...
    D('closeup', 'Cinematics/Kael/pose_help_up', 'memory'), D('pause', '2.4'),
    D('clear'), D('anim', 'kael:-'), D('surge'), # ...and closes into an involuntary fist
    L('Kael', 'Contener. Eliminar el vector.', 'perdida_control'),
    L('Cero', '¡Esa no es tu voz!'),
    D('pause', '1.0'),
    L('Kael', 'Entonces... haz que se detenga.', 'dolor'),
    D('pause', '1.2'), D('music', '1'),
    L('##kael', ''),                             # IV-K07 «La amenaza tiene rostro» — the rival is Cero
    D('music', '0'),
    D('shot', 'Cinematics/ElCiclo/duel_arena_wide'), D('pause', '2.2'), D('clear'),          # 1 · the arena, two figures
    D('anim', 'kael:heavy_breath'), D('closeup', 'expr:agotamiento', 'right'), D('pause', '1.6'),   # 2 · Kael, exhausted
    D('shot', 'Cinematics/ElCiclo/duel_faces'), D('pause', '2.0'), D('clear'),             # 3–4 · Cero; looks, silence
    L('Cero', 'Todavía podemos arreglarlo.'),
    L('Kael', 'Eso es lo que quiero creer.', 'tristeza'),
    L('Cero', 'Entonces baja la espada.'),
    D('pause', '0.9'), D('pulse'), D('seize', '3.2:resist_arm'),                            # 5–6 · the injection; the sword
    D('shot', 'Cinematics/ElCiclo/kael_resist'), D('pause', '1.4'), D('clear'),
    L('Kael', 'Mis manos ya no siempre me pertenecen.', 'perdida_control'),
    D('closeup', 'Cinematics/LaCreacion/cero_tear', 'left'), D('pause', '1.2'),           # 7 · Cero understands
    L('Cero', 'Kael...'),
    D('clear'), D('regain'), D('anim', 'kael:heavy_breath'), D('pause', '1.0'),           # 8 · a last attempt
    L('Kael', 'No te estoy odiando, Cero. Estoy intentando impedir otra tragedia.', 'determinacion'),
    D('pulse'), D('seize', '1.8:rigid'), D('shot', 'Cinematics/ElCiclo/kael_lost_control'),  # 9 · the mandate takes him
    D('pause', '1.4'), D('clear'), D('anim', 'kael:-'), D('music', '1'),
    L('##phase2', ''),                           # F02 «Lo que obliga a luchar»
    D('surge'),
    L('Cero', '¡Recuerda quién eres!'), L('Kael', 'Lo intento.', 'dolor')]}))
d['objectives'].append(t({'id': 'act4.obj.duel', 'text': 'La Cámara de las Espadas Hermanas', 'x': (X0 + X1) * .5, 'y': F,
                          'doneFlag': 'FinalDuelWon', 'requires': 'FinalChoiceCommitted'}))

# ------------------------------------------------------------------ dressing: the heart of the host, far behind the play plane
Dec = g['decor'].append
V = 'act4/'
Dec(t({'type': 'landmark', 'style': V + 'bg_6', 'x': 1023.0, 'y': 49.0, 'h': 22.0, 'scale': .5, 'order': -82, 'color': '#A08898B0'}))
Dec(t({'type': 'piece', 'style': V + 'heart_core', 'x': 1023.0, 'y': 41.0, 'h': 16.0, 'order': -60, 'scale': 1, 'color': '#C890A8', 'rot': 0.0}))
for style, x, y, h, flip, order, color in (('arch_great', 1009.0, F, 9.0, 1, -16, '#E0C8D0'), ('arch_great', 1037.0, F, 9.0, -1, -16, '#E0C8D0'),
                                           ('vessel_a', 1016.0, 60.0 - 1.6, 1.6, 1, -10, '#FFFFFF'), ('vessel_b', 1031.0, 60.0 - 1.4, 1.4, -1, -10, '#FFFFFF'),
                                           ('glow_sprouts', 1012.0, F, .7, 1, -4, '#FFFFFF'), ('glow_sprouts', 1035.0, F, .7, -1, -4, '#FFFFFF')):
    Dec(t({'type': 'piece', 'style': V + style, 'x': x, 'y': y, 'h': h, 'order': order, 'scale': flip, 'color': color, 'rot': 0.0}))
for x, y, w, color, speed in ((1023.0, 46.0, 30, '#D87893', .25), (1023.0, 44.0, 12, '#FFE0E8', .5), (1010.0, 40.0, 6, '#8AEA64', .4),
                              (1036.0, 40.0, 6, '#64DDD7', .4)):
    Dec(t({'type': 'light', 'x': x, 'y': y, 'w': w, 'scale': .8, 'color': color, 'speed': speed}))
Dec(t({'type': 'motes', 'x': 1023, 'y': 47, 'w': 34, 'h': 20, 'count': 24, 'color': '#FFE0EA', 'order': -3}))

open(path, 'w', encoding='utf-8', newline='\n').write(json.dumps(d, indent=1, ensure_ascii=False))
print('act4 B01 authored')
