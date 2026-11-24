"""Acto IV — Santuario del Pulso, increment 2: the common world IV00–IV06. Run after author_act3_pacing.py.
Idempotent: elements tagged "_src": "act4a" are removed before re-adding.
Design: 09_docs/Acto_4/INNER_ABYSS_Acto_IV_Guion_Completo.md §3.1 (rooms, connections), §4 escenas IV-01…IV-08, §10.2 (enemies).
Art: the production sheets of 09_docs/Acto_4 exported by cut_act4.py (platform skins, pieces, painted interiors as far
backdrops); the concept boards with text are references only (no Núcleo boss, no invented characters).
  IV00 Umbral de la Ciudad Herida  floor 37.8 (x 656–676) — the city behind (escena IV-01, a look back), checkpoint
  IV01 Venas del Último Eco        37.8 → 49.8 (x 676–702) — first climb, residual enemies (IV-02); a hole drops to IV03
  IV02 Galería de las Espadas      floor 49.8 (x 702–728) — the engraving of the sister blades (IV-03, examine with E)
  IV03 Ventrículo Caído            floor 25.8 (x 686–752) — the descent; a return artery (lift) wakes as a shortcut to IV04
  IV04 Puente de Resonancia        bridge 43.8 (x 728–754) — telegraphed pressure pulses, a crust Kael cuts (IV-04); the
                                   lower ventricle is the side path around it — loop IV01–IV02–IV04–IV03
  IV05 Cámara de los Ecos          floor 37.8 (x 752–780) — echoes of the Aldea (IV-05), the Bosque by D1 (IV-06) and the
                                   enfermería (IV-07)
  IV06 Torre de Sincronía          floor 37.8 (x 780–800) — the LAST cooperative puzzle (IV-08): Kael wakes the diastolic
                                   anchor (Impacto), Cero infiltrates the systolic niche (Infiltración), then both at the gate (F)
IV07 lies beyond the gate: next increment (blocked marker).
usage: python author_act4_common.py <path to SC_Act1_Prototype.json>"""
import json, sys

path = sys.argv[1]
d = json.loads(open(path, encoding='utf-8').read())
g = d['geometry']
TAG = 'act4a'
F = 37.8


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

# ------------------------------------------------------------------ open the Salida del Silencio towards the Sanctuary
before = len(g['solids'])
g['solids'] = [s for s in g['solids'] if not (s.get('_src') == 'act3e' and abs(s['x0'] - 654) < .01 and abs(s['top'] - 50) < .01 and abs(s['bottom'] - 33.8) < .01)]
assert len(g['solids']) in (before, before - 1)
for door in g['doors']:
    if door['id'] == 'act4.door.pulse':
        door['flags'] = ['Act3Completed']
        door['label'] = 'Una membrana pesada late hacia el Santuario del Pulso.'
        door['openMessage'] = 'La membrana se abre: el Santuario del Pulso.'
d['entries'] = [e for e in d['entries'] if e.get('id') != 'act4.block.pulse']
for a in d['areas']:
    if a['id'] == 'act3.area.silence': a['maxX'] = 656.0
for s in d['sectors']:
    if s['id'] == 'act3.sector.city': s['w'] = 350
d['areas'].append(t({'id': 'act4.area.sanctuary', 'name': 'Santuario del Pulso', 'minX': 656.0, 'maxX': 1200.0, 'color': '#D87893',
                     'rockTint': '#FFEEF2', 'terrain': 'act4', 'backdropMix': 0.8, 'tendrils': '#C64C93'}))
d['sectors'].append(t({'id': 'act4.sector.sanctuary', 'name': 'Santuario del Pulso', 'coreId': 'act4.core.sanctuary',
                       'x': 656, 'y': 18, 'w': 150, 'h': 48}))

# ------------------------------------------------------------------ rooms and links
rooms = [
    ('a4iv00', 'IV00 · Umbral de la Ciudad Herida', 656.0, 676.0, 37.2, 50.0),
    ('a4iv01', 'IV01 · Venas del Último Eco', 676.0, 702.0, 37.2, 56.0),
    ('a4iv02', 'IV02 · Galería de las Espadas', 702.0, 728.0, 49.2, 60.0),
    ('a4iv03', 'IV03 · Ventrículo Caído', 686.0, 752.0, 25.2, 37.0),
    ('a4iv04', 'IV04 · Puente de Resonancia', 728.0, 754.0, 37.2, 52.0),
    ('a4iv05', 'IV05 · Cámara de los Ecos', 754.0, 780.0, 37.2, 50.0),
    ('a4iv06', 'IV06 · Torre de Sincronía', 780.0, 800.0, 37.2, 62.0),
]
for rid, name, x0, x1, y0, y1 in rooms:
    d['rooms'].append(t({'id': rid, 'name': name, 'area': 'sanctuary', 'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1}))
for a, b, kind, flag in (('a3c25', 'a4iv00', 'path', 'Act3Completed'), ('a4iv00', 'a4iv01', 'path', None), ('a4iv01', 'a4iv02', 'vertical', None),
                         ('a4iv01', 'a4iv03', 'vertical', None), ('a4iv02', 'a4iv04', 'path', None), ('a4iv03', 'a4iv04', 'shortcut', 'act4.lift.ventricle'),
                         ('a4iv03', 'a4iv05', 'vertical', None), ('a4iv04', 'a4iv05', 'path', None), ('a4iv05', 'a4iv06', 'path', None)):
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


S(654.0, 656.0, 50.0, 42.8)          # wall above the membrane door of the Salida del Silencio
# IV00
S(656.0, 676.0, F, 33.8)
S(654.0, 676.0, 52.0, 50.0)
S(674.0, 676.0, 58.0, 52.0)          # step between the vaults of IV00 and IV01
# IV01: the floor has a hole (690–694) down into the ventricle; a climb of single jumps to the gallery (49.8)
S(676.0, 690.0, F, 33.8)
S(694.0, 702.0, F, 33.8)
S(676.0, 702.0, 58.0, 56.0)
S(700.0, 702.0, 62.0, 58.0)
for x0, x1, top, art in ((680.5, 683.5, 39.8, 'pad_c'), (685.0, 688.0, 41.8, 'pad_a'), (689.5, 692.5, 43.8, 'plat_small'),
                         (694.0, 697.0, 45.8, 'pad_b'), (698.0, 701.0, 47.8, 'pad_d')):
    P(x0, x1, top, art, art_top=.06 if art.startswith('pad') else .22)
# IV02
S(702.0, 728.0, 49.8, 45.8)
S(700.0, 730.0, 62.0, 60.0)
S(728.0, 730.0, 62.0, 54.0)
# IV03: the long ventricle below IV01, IV02 and the bridge; climbs back up east into IV05
S(684.0, 686.0, 33.8, 21.8)
S(686.0, 752.0, 25.8, 21.8)
for x0, x1, top in ((748.0, 750.6, 27.8), (744.4, 747.0, 29.8), (748.4, 751.0, 31.8), (744.8, 747.4, 33.8), (748.8, 751.4, 35.8)):
    P(x0, x1, top, 'pad_e', art_top=.06)
P(704.0, 707.0, 27.8, 'plat_tiny', art_top=.12)     # a perch in the high part of the ventricle (under the gallery)
P(708.5, 711.5, 29.8, 'plat_bud', art_top=.2)
# the return artery: a membrane lift that sleeps at the bottom until its valve wakes it (shortcut IV03 → IV04)
g['movers'].append(t({'id': 'act4.lift.ventricle', 'x0': 732.1, 'y0': 25.8, 'x1': 732.1, 'y1': 43.8, 'w': 2.4, 'speed': 2.6, 'pause': 1.4,
                      'requiresFlag': 'act4.lift.ventricle', 'leverX': 736.0, 'leverY': 25.8, 'label': 'Despertar la arteria de retorno'}))
# IV04: the bridge of resonance — arches, a gap the artery fills, two pressure pulses (wait for them), a crust Kael cuts
P(728.0, 732.0, 43.8, 'bridge_arch_c', kind='membrane', art_top=.05, art_scale=1.2)
P(734.6, 739.0, 43.8, 'bridge_arch_b', kind='membrane', art_top=.05, art_scale=1.2)
P(743.0, 746.0, 43.8, 'pad_c', kind='membrane', art_top=.06)
P(750.0, 754.0, 43.8, 'bridge_arch_a', kind='membrane', art_top=.05, art_scale=1.2)
for x0, x1, phase in ((739.4, 742.6, 0.0), (746.4, 749.6, 1.3)):
    g['pulses'].append(t({'x0': x0, 'x1': x1, 'top': 43.8, 'on': 2.4, 'off': 1.3, 'phase': phase}))
g['gates'].append(t({'id': 'act4.gate.bridge_crust', 'kind': 'cyst', 'x': 751.6, 'y': 43.8, 'h': 3.0, 'w': 1.0}))
S(728.0, 756.0, 54.0, 52.0)
# IV05
S(752.0, 780.0, F, 33.8)
S(754.0, 782.0, 52.0, 50.0)
# IV06: the tower of the last Synchrony
S(780.0, 800.0, F, 33.8)
S(780.0, 802.0, 64.0, 62.0)
S(780.0, 782.0, 62.0, 52.0)
for x0, x1, top, art in ((790.0, 793.0, 39.8, 'pad_a'), (786.0, 789.0, 41.8, 'pad_c'), (790.5, 793.5, 43.8, 'pad_b'),
                         (786.5, 789.5, 45.8, 'pad_d'), (791.0, 794.0, 47.8, 'plat_tiny')):
    P(x0, x1, top, art, art_top=.06 if art.startswith('pad') else .12)
S(782.0, 789.0, 49.8, 49.0)          # the systolic ledge
S(782.0, 786.6, 52.4, 52.0)          # roof of the systolic niche (the veil seals only the niche)
G = g['gates'].append
G(t({'id': 'act4.seal.diastole', 'kind': 'anchor', 'x': 795.0, 'y': F, 'h': 1.2, 'w': 0.8}))
G(t({'id': 'act4.veil.systole', 'kind': 'dense', 'x': 786.2, 'y': 49.8, 'h': 2.6, 'w': 1.0}))
G(t({'id': 'act4.gate.last_sync', 'kind': 'sync', 'x': 799.0, 'y': F, 'h': 4.8, 'w': 1.2,
     'requires': 'act4.seal.diastole&act4.seal.systole',
     'hint': 'Dos ritmos sellan la Torre: el ancla diastólica del suelo (Impacto de Kael) y la válvula sistólica tras el velo (Infiltración de Cero). Luego, juntos.'}))
g['valves'].append(t({'id': 'act4.seal.systole', 'x': 783.6, 'y': 49.8, 'label': 'Abrir la válvula sistólica',
                      'message': 'La válvula sistólica late. Falta el otro ritmo.'}))
S(798.0, 802.0, 62.0, 42.6)          # above the gate
S(800.0, 804.0, F, 33.8)
S(802.0, 804.0, 62.0, 33.8)          # IV07 is the next increment
for x0, x1, y0, y1, rnd in ((654.0, 656.2, 38.0, 42.8, .5), (656.0, 676.2, 38.0, 50.0, 2.0), (676.0, 702.2, 38.0, 56.0, 2.2),
                            (690.0, 694.0, 25.6, 38.2, .4), (702.0, 728.2, 50.0, 60.0, 2.0), (686.0, 702.2, 26.0, 33.8, 1.4),
                            (702.0, 728.2, 26.0, 45.8, 2.0), (728.0, 752.2, 26.0, 52.0, 2.0), (728.0, 754.2, 38.0, 52.0, 2.0),
                            (752.0, 780.2, 38.0, 50.0, 2.0), (780.0, 800.2, 38.0, 62.0, 2.2), (800.0, 802.2, 38.0, 42.6, .4)):
    g['cave']['carves'].append(t({'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1, 'round': rnd}))

# ------------------------------------------------------------------ entries
E = d['entries'].append
L = lambda s, x: {'speaker': s, 'text': x}
E(t({'type': 'checkpoint', 'id': 'act4.cp.threshold', 'x': 659.0, 'y': F}))
E(t({'type': 'checkpoint', 'id': 'act4.cp.ventricle', 'x': 690.0, 'y': 25.8}))
E(t({'type': 'checkpoint', 'id': 'act4.cp.echoes', 'x': 757.0, 'y': F}))
E(t({'type': 'checkpoint', 'id': 'act4.cp.tower', 'x': 783.0, 'y': F}))
E(t({'type': 'mutagen', 'id': 'act4.mutagen.ventricle', 'x': 705.5, 'y': 28.4, 'amount': 2}))
E(t({'type': 'blocked', 'id': 'act4.block.iv07', 'label': 'IV07 · Atrio de la Inyección', 'x': 803.0, 'y': 38.6}))
# IV-03 — the sister blades (examine)
E(t({'type': 'echo', 'id': 'SisterBladesEchoSeen', 'label': 'las espadas hermanas', 'x': 715.0, 'y': 49.8, 'style': 'act4/valve_mid', 'h': 2.6, 'lines': [
    L('Cero', '¿Recuerdas cuando me diste esta espada?'), L('Kael', 'Recuerdo que no sabías sostenerla.'),
    L('Cero', 'Dijiste que estarías aquí.'), L('Kael', 'Todavía estoy.')]}))
# IV-05 — the Aldea (examine)
E(t({'type': 'echo', 'id': 'EchoVillageSeen', 'label': 'una flor luminosa', 'x': 759.0, 'y': F, 'style': 'act4/glow_mushroom', 'h': 1.3, 'lines': [
    L('Cero', 'Luma dijo que me enseñaría los nombres de todo.'), L('Kael', 'Lo recuerdo.'),
    L('Cero', '¿Crees que aún podamos volver?'), L('Kael', 'Quiero creerlo.')]}))
# IV-06 — the Bosque, by the decision of the Act II (D1); a save without D1 hears a neutral line
E(t({'type': 'echo', 'id': 'EchoForestSeen', 'label': 'la membrana del Bosque', 'x': 767.0, 'y': F, 'style': 'act4/valve_great', 'h': 3.0, 'lines': [
    {'speaker': '#regenerate', 'text': ''},
    L('Kael', 'En el Bosque parecía que la membrana sanaba.'), L('Cero', 'Lo parecía... y yo quería creerlo.'),
    {'speaker': '#contain', 'text': ''},
    L('Cero', 'En el Bosque escogimos detener el daño, aunque no curarlo.'), L('Kael', 'A veces proteger significa saber hasta dónde llegar.'),
    {'speaker': '#neutral', 'text': ''},
    L('Cero', 'El Bosque respiraba con nosotros.'), L('Kael', 'Todavía lo hace, en alguna parte.')]}))
N = d['enemies'].append
N(t({'kind': 'immune', 'profile': 'a4_echo', 'x': 685.0, 'y': F, 'health': 8, 'zone': 2.2}))                # IV01: a residual guardian
N(t({'kind': 'macrophage', 'profile': 'a4_crawler', 'x': 718.0, 'y': 25.8, 'health': 6, 'zone': 3.0}))     # IV03
N(t({'kind': 'fragment', 'profile': 'a4_defender', 'variant': 'agile', 'x': 694.0, 'y': 25.8, 'health': 10, 'zone': 2.4}))  # IV03 elite (optional side)
N(t({'kind': 'parasite', 'profile': 'a4_drifter', 'x': 741.0, 'y': 48.0, 'health': 4, 'zone': 2.4}))      # IV04 over the bridge
N(t({'kind': 'spore', 'profile': 'a4_sprout', 'x': 722.0, 'y': 49.8, 'health': 5, 'zone': 1.0}))         # IV02 east, over the bridge

# ------------------------------------------------------------------ scenes IV-01, IV-02, IV-04, IV-07, IV-08
D = d['dialogues'].append
D(t({'id': 'Act4Entered', 'sequence': 'reveal', 'x': 659.0, 'y': 42.0, 'w': 1.8, 'h': 8.0, 'focusX': 640.0, 'focusY': 46.0, 'zoom': 8.2,
     'requiresFlag': 'Act3Completed', 'autosave': True, 'cue': 'Heartbeat', 'lines': [
    L('Cero', 'Está empeorando más rápido de lo que pensé.'), L('Kael', 'Lo sé.'),
    L('Cero', 'No voy a dejar que termine así.'), L('Kael', 'Entonces... escucha antes de intentar repararlo todo.')]}))
D(t({'id': 'A4_VeinsEchoSeen', 'x': 679.0, 'y': 42.0, 'w': 1.8, 'h': 8.0, 'lines': [
    L('Cero', 'Antes todo esto brillaba.'), L('Kael', 'Todavía queda una parte viva.'), L('Cero', 'Pues vamos hacia ella.')]}))
D(t({'id': 'A4_PulseWaitSeen', 'x': 730.0, 'y': 46.0, 'w': 1.8, 'h': 5.0, 'lines': [
    L('Kael', 'No resistas el pulso. Espera a que termine.'), L('Cero', 'Ya me conoces. Nunca se me dio bien esperar.'),
    L('Kael', 'Eso también lo recuerdo.')]}))
D(t({'id': 'EchoInfirmarySeen', 'x': 774.0, 'y': 42.0, 'w': 1.8, 'h': 8.0, 'lines': [
    L('Cero', 'Creí que podía salvarlos.'), L('Kael', 'Sé que lo creíste.'), L('Cero', 'Eso no cambia lo que hice.'), L('Kael', 'No.')]}))
D(t({'id': 'A4_LastSyncTalkSeen', 'x': 796.4, 'y': 42.0, 'w': 1.6, 'h': 8.0, 'requiresFlag': 'act4.seal.diastole', 'lines': [
    L('Kael', 'A mi señal.'), L('Cero', 'Como siempre.'), L('Kael', 'Uno... dos...'), L('Cero y Kael', '¡Ahora!')]}))
D(t({'id': 'LastSyncGateOpen', 'x': 801.0, 'y': 40.0, 'w': 1.2, 'h': 4.0, 'requiresFlag': 'act4.gate.last_sync', 'autosave': True, 'lines': []}))
d['objectives'].append(t({'id': 'act4.obj.sanctuary', 'text': 'Cruzad el Santuario del Pulso hacia su corazón', 'x': 790.0, 'y': F,
                          'doneFlag': 'act4.seal.diastole', 'requires': 'Act3Completed'}))
d['objectives'].append(t({'id': 'act4.obj.last_sync', 'text': 'Abrid juntos la Torre de Sincronía', 'x': 799.0, 'y': F,
                          'doneFlag': 'act4.gate.last_sync', 'requires': 'act4.seal.diastole'}))

# ------------------------------------------------------------------ dressing: painted interiors, arches, hearts, pods, glow
Dec = g['decor'].append
V = 'act4/'


def piece(style, x, y, h, flip=1, order=-8, color='#FFFFFF', rot=0.0):
    Dec(t({'type': 'piece', 'style': V + style, 'x': x, 'y': y, 'h': h, 'order': order, 'scale': flip, 'color': color, 'rot': rot}))


def light(x, y, w, color, speed=.35, scale=.8):
    Dec(t({'type': 'light', 'x': x, 'y': y, 'w': w, 'scale': scale, 'color': color, 'speed': speed}))


# the painted interiors of the Sanctuary, far behind (parallax), darkened so the play plane reads first
for style, x, y, h, par in (('bg_1', 666.0, 45.0, 17.0, .45), ('bg_2', 689.0, 47.0, 20.0, .5), ('bg_5', 715.0, 55.0, 14.0, .45),
                            ('bg_3', 719.0, 33.0, 22.0, .5), ('bg_4', 741.0, 46.0, 17.0, .45), ('bg_1', 767.0, 44.0, 15.0, .45),
                            ('bg_5', 790.0, 50.0, 22.0, .5)):
    Dec(t({'type': 'landmark', 'style': V + style, 'x': x, 'y': y, 'h': h, 'scale': par, 'order': -80, 'color': '#A8909CB0'}))
# IV00: the gate of the Sanctuary, the city behind
piece('arch_great', 670.5, F, 6.4, 1, -14, '#F0D8DE')
piece('heart_bud', 661.5, F, 2.6, -1, -9)
piece('glow_sprouts', 666.0, F, .9, 1, -4)
piece('hanging_pods', 664.0, 50.0 - 3.4, 3.4, 1, -10)
# IV01: veins, pods, a first glimpse of the heart through an opening
piece('wall_column_a', 677.4, F, 8.0, 1, -12)
piece('vessel_a', 690.0, 53.0, 2.0, 1, -10)
piece('hanging_pods_b', 696.0, 56.0 - 3.6, 3.6, -1, -10)
piece('glow_pods', 683.0, F, .9, 1, -4)
piece('heart_core', 689.0, 50.5, 4.4, 1, -40, '#E8B8C8')
# IV02: the gallery of the sister blades
piece('arch_mid', 708.0, 49.8, 6.0, 1, -14)
piece('arch_mid', 722.0, 49.8, 6.0, -1, -14)
piece('shrine_c', 712.4, 49.8, 2.4, 1, -8)
piece('shrine_c', 717.6, 49.8, 2.4, -1, -8)
piece('fronds_a', 705.0, 49.8, .9, 1, -4)
piece('drip_curtain', 715.0, 60.0 - 2.4, 2.4, 1, -10)
# IV03: the fallen ventricle — vents, pillars, the dark frame of the floor
piece('vent_steam', 698.0, 25.8, 2.4, 1, -8)
piece('vent_small', 726.0, 25.8, 1.3, -1, -8)
piece('pillar_c', 713.0, 25.8, 7.0, 1, -16)
piece('pillar_a', 739.5, 25.8, 7.4, -1, -16)
piece('pod_cluster', 744.0, 25.8, 1.6, 1, -6)
piece('frame_floor_b', 700.0, 25.0, 1.6, 1, -3, '#C8A0B0')
piece('glow_line', 720.0, 25.8, .8, 1, -4)
# IV04: the bridge — vessel cords, hanging pods
piece('vessel_b', 741.0, 51.0, 1.4, 1, -10)
piece('hanging_pods', 736.0, 52.0 - 3.2, 3.2, -1, -10)
piece('drip_a', 748.0, 52.0 - 3.0, 3.0, 1, -10)
# IV05: the chamber of echoes — the infirmary in shadows (dark, abstract), the flower, the breathing membrane
for x, h in ((771.5, 2.0), (774.0, 2.3), (776.5, 1.9)):
    Dec(t({'type': 'piece', 'style': 'act3/capsule_tall', 'x': x, 'y': F, 'h': h, 'order': -9, 'scale': 1, 'color': '#3A2C38'}))
piece('orb_cluster', 762.5, 50.0 - 2.4, 2.4, 1, -10, '#E0C8D0')
piece('glow_sprouts', 756.0, F, .8, -1, -4)
# IV06: the tower — the two rhythms, valves and a great arch
piece('valve_small', 795.0, F + .05, 2.2, 1, -9, '#E8FFF8')
piece('pillar_b', 782.4, F, 11.6, 1, -14)
piece('arch_vein_b', 790.0, 62.0 - 4.0, 4.0, 1, -12)
piece('bulb_sprout', 787.0, 49.8, .9, 1, -4)
for x, y, w, color, speed in ((666.0, 43.0, 18, '#FF9AB4', .35), (689.0, 50.0, 12, '#FFC0C8', .5), (689.0, 41.0, 10, '#64DDD7', .4),
                              (715.0, 53.0, 16, '#64DDD7', .3), (712.4, 51.0, 3, '#8AEA64', .6), (717.6, 51.0, 3, '#FF6F8A', .6),
                              (719.0, 30.0, 26, '#D87893', .3), (698.0, 27.5, 4, '#64DDD7', .7), (741.0, 47.0, 22, '#D87893', .35),
                              (759.0, 39.5, 4, '#FFF0B8', .5), (767.0, 40.5, 6, '#9FF0C8', .45), (774.0, 39.5, 10, '#7A5A8A', .25),
                              (790.0, 48.0, 18, '#D87893', .3), (795.0, 39.0, 4, '#64DDD7', .6), (784.0, 51.0, 3, '#8AEA64', .6)):
    light(x, y, w, color, speed)
for x, y, w, h, color in ((666, 44, 20, 10, '#FFD0DC'), (689, 47, 24, 16, '#FFD8E0'), (715, 55, 24, 8, '#C8FFF0'),
                          (719, 33, 60, 12, '#FFC8D8'), (767, 43, 24, 10, '#FFE8F0'), (790, 50, 18, 22, '#D8FFF4')):
    Dec(t({'type': 'motes', 'x': x, 'y': y, 'w': w, 'h': h, 'count': 18, 'color': color, 'order': -3}))

open(path, 'w', encoding='utf-8', newline='\n').write(json.dumps(d, indent=1, ensure_ascii=False))
print('act4 common world authored:', len(rooms), 'rooms')
