"""Acto III — Ciudad de Carne, increment 5: Distrito del Silencio (C22–C25), the close of the act. Run after author_act3_zone_d.py.
Idempotent: elements tagged "_src": "act3e" are removed before re-adding.
Design: 09_docs/acto_3/INNER_ABYSS_Acto_III_Guion_Mapa_Claude.md §2 (rooms, graph), §5 escenas 19–24.
  C22 Calle del Eco          floor 31.8 (x 574–598) — after the truth (escena 19 + Act II variant); a vein back to C11;
                             after the disaster: refugees, dark shops, green membranes, the fallen flower (escena 22)
  C23 Jardines Marchitos     floor 43.8 (x 584–616) — withered gardens, a family asks for help (escena 20); drops into C24
  C24 Enfermería en Crisis   floor 25.8 (x 598–622) — the healing attempt (escena 21, HealingAttempt2D); stricken afterwards
  C25 Salida del Silencio    floor 37.8 (x 622–654) — the limit of trust (escena 23), the door towards the pulse (escena 24)
Graph: C21→C22; C22↔C23 (shaft), C23→C24 (drop), C22↔C24 (drop / climb): the infected circuit; C24→C25 through a sphincter
that gives way once the aftermath has been seen in C22 (escena 22 comes before the exit); C22↔C11 (vein).
Clean and stricken versions of the rooms: entries/decor with "hideFlag" / "requiresFlag" = A3_HealingAttemptDisasterComplete.
usage: python author_act3_zone_e.py <path to SC_Act1_Prototype.json>"""
import json, sys

path = sys.argv[1]
d = json.loads(open(path, encoding='utf-8').read())
g = d['geometry']
TAG = 'act3e'
F22, F23, F24, F25, F11 = 31.8, 43.8, 25.8, 37.8, 29.4
DIS = 'A3_HealingAttemptDisasterComplete'
SEEN = 'A3_CityAftermathSeen'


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


# ------------------------------------------------------------------ open the records towards the district
drop_solid('act3d', 572.0, 574.0, 46.0, 31.8)      # records east wall → the passage into C22
d['entries'] = [e for e in d['entries'] if e.get('id') != 'act3.block.c22']
for a in d['areas']:
    if a['id'] == 'act3.area.threshold':
        a['maxX'] = 574.0
d['areas'].append(t({'id': 'act3.area.silence', 'name': 'Distrito del Silencio', 'minX': 574.0, 'maxX': 660.0,
                     'color': '#A7DB69', 'rockTint': '#EEF4E6', 'terrain': 'act3', 'backdropMix': 0.75, 'tendrils': '#7FA35A'}))
for s in d['sectors']:
    if s['id'] == 'act3.sector.city':
        s['x'], s['y'], s['w'], s['h'] = 306, 7, 354, 63

# ------------------------------------------------------------------ rooms and links
rooms = [
    ('a3c22', 'C22 · Calle del Eco', 574.0, 598.0, 31.2, 42.0),
    ('a3c23', 'C23 · Jardines Marchitos', 584.0, 618.0, 43.2, 54.0),
    ('a3c24', 'C24 · Enfermería en Crisis', 598.0, 622.0, 25.2, 42.0),
    ('a3c25', 'C25 · Salida del Silencio', 622.0, 654.0, 37.2, 50.0),
]
for rid, name, x0, x1, y0, y1 in rooms:
    d['rooms'].append(t({'id': rid, 'name': name, 'area': 'city', 'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1}))
for a, b, kind, flag in (('a3c21', 'a3c22', 'path', None), ('a3c22', 'a3c23', 'vertical', None), ('a3c23', 'a3c24', 'vertical', None),
                         ('a3c22', 'a3c24', 'vertical', None), ('a3c24', 'a3c25', 'path', SEEN),
                         ('a3c22', 'a3c11', 'shortcut', 'act3.conduit.echo')):
    link = {'a': a, 'b': b, 'kind': kind}
    if flag: link['requiresFlag'] = flag
    d['links'].append(t(link))

# ------------------------------------------------------------------ tissue
S = lambda x0, x1, top, bottom: g['solids'].append(t({'x0': x0, 'x1': x1, 'top': top, 'bottom': bottom}))
P = lambda x0, x1, top, kind: g['platforms'].append(t({'x0': x0, 'x1': x1, 'top': top, 'kind': kind}))
S(572.0, 574.0, 46.0, 35.8)        # records east wall above the passage
# C22 Calle del Eco
S(574.0, 598.0, F22, 21.8)         # street floor (its east face drops into C24)
S(574.0, 584.0, 46.0, 42.0)        # vault (west of the shaft up to the gardens)
for x0, x1, top, kind in ((588.0, 591.0, 33.8, 'nodule'), (592.6, 595.4, 35.8, 'membrane'), (588.4, 591.2, 37.8, 'nodule'),
                          (583.4, 586.2, 39.8, 'membrane'), (584.0, 586.0, 41.8, 'membrane'), (584.0, 586.0, F23, 'membrane')):
    P(x0, x1, top, kind)           # up the street to the shaft of the gardens (every step a single jump)
# C23 Jardines Marchitos
S(586.0, 612.0, F23, 42.0)         # gardens floor = vault of the street and of the infirmary
S(582.0, 584.0, 56.0, 44.0)        # west wall
S(584.0, 616.0, 56.0, 54.0)        # vault
S(616.0, 618.0, 56.0, 44.0)        # east wall (the drop shaft 612–616 opens into C24)
S(618.0, 622.0, 56.0, 44.0)        # rock between the gardens and the exit
P(592.0, 595.0, 45.8, 'nodule')    # a terrace of the gardens
P(597.6, 600.6, 47.8, 'membrane')  # … and its upper bed (mutagen)
# C24 Enfermería en Crisis
S(598.0, 622.0, F24, 21.8)         # infirmary floor
S(616.0, 622.0, 44.0, 42.0)        # vault east of the shaft
for x0, x1, top in ((601.4, 603.8, 27.8), (598.2, 600.6, 29.8)):
    P(x0, x1, top, 'nodule')       # back up to the street (25.8 → 31.8 in single jumps)
for x0, x1, top, kind in ((617.6, 620.2, 27.8, 'nodule'), (613.6, 616.2, 29.8, 'membrane'), (617.8, 620.4, 31.8, 'nodule'),
                          (613.8, 616.4, 33.8, 'membrane'), (618.6, 621.2, 35.8, 'nodule')):
    P(x0, x1, top, kind)           # the east climb to the sphincter of the exit
S(622.0, 626.0, F25, 21.8)         # east wall of the infirmary = the threshold of C25
# C25 Salida del Silencio
S(626.0, 654.0, F25, 33.8)         # exit floor
S(622.0, 624.0, 52.0, 42.0)        # west wall above the sphincter
S(622.0, 656.0, 52.0, 50.0)        # vault
S(654.0, 656.0, 50.0, 33.8)        # east wall (the pulse lies beyond)
P(633.0, 636.0, 40.6, 'nodule')    # a balcony over the city behind
g['doors'].append(t({'id': 'act3.door.silence_exit', 'x': 623.4, 'y': F25, 'w': 1.0, 'h': 4.2, 'flags': [SEEN],
                     'label': 'Un esfínter contraído. Late al ritmo de la enfermería.',
                     'openMessage': 'El esfínter cede: el camino hacia la salida del distrito queda abierto.'}))
g['doors'].append(t({'id': 'act4.door.pulse', 'x': 651.8, 'y': F25, 'w': 1.2, 'h': 5.0, 'flags': ['act4.unlocked'],
                     'label': 'Más allá late el Santuario del Pulso. (Acto IV: en desarrollo)'}))
for x0, x1, y0, y1, rnd in ((572.0, 574.2, 32.0, 35.8, .6), (574.0, 598.2, 32.0, 42.0, 1.6), (584.0, 586.0, 40.0, 44.2, .4),
                            (584.0, 616.2, 44.0, 54.0, 2.0), (612.0, 616.0, 41.8, 44.2, .4), (598.0, 622.2, 26.0, 42.0, 2.0),
                            (622.0, 654.2, 38.0, 50.0, 2.2)):
    g['cave']['carves'].append(t({'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1, 'round': rnd}))

# ------------------------------------------------------------------ entries
E = d['entries'].append
L = lambda s, x: {'speaker': s, 'text': x}
M = lambda marker: {'speaker': '#', 'text': marker}
E(t({'type': 'checkpoint', 'id': 'act3.cp.echo', 'x': 580.0, 'y': F22}))
E(t({'type': 'checkpoint', 'id': 'act3.cp.crisis', 'x': 602.6, 'y': F24}))
E(t({'type': 'checkpoint', 'id': 'act3.cp.exit', 'x': 628.4, 'y': F25}))
E(t({'type': 'sanctuary', 'id': 'act3.sanctuary.silence', 'label': 'Salida del Silencio', 'x': 640.0, 'y': F25, 'style': 'shrine_petals'}))
E(t({'type': 'mutagen', 'id': 'act3.mutagen.gardens', 'x': 599.1, 'y': 48.4, 'amount': 2}))
E(t({'type': 'blocked', 'id': 'act4.block.pulse', 'label': 'Santuario del Pulso (Acto IV)', 'x': 655.0, 'y': 38.6}))
# the vein between the Calle del Eco and the Enfermería Celular (C11)
E(t({'type': 'vein_conduit', 'id': 'act3.conduit.echo', 'label': 'Entrar en la vena (hacia la Enfermería Celular)',
     'x': 576.4, 'y': F22, 'tx': 410.2, 'ty': F11}))
E(t({'type': 'vein_conduit', 'id': 'act3.conduit.echo_return', 'label': 'Entrar en la vena (hacia la Calle del Eco)', 'style': 'act3.conduit.echo',
     'x': 412.2, 'y': F11, 'tx': 577.8, 'ty': F22}))
# C22 before: a citizen of the street, still opening the stall
E(t({'type': 'npc', 'id': 'act3.npc.echo_vendor', 'label': 'Vecina del Eco', 'x': 594.0, 'y': F22, 'color': '#FFE0C8', 'style': 'Citizen', 'h': 1.0,
     'hideFlag': DIS, 'lines': [L('Vecina del Eco', 'Aquí cada voz vuelve tres veces. Por eso hablamos bajito.'),
                                L('Cero', '¿Y qué dicen las voces hoy?'), L('Vecina del Eco', 'Que la enfermería de abajo está llena.')],
     'repeat': 'Bajito, por favor.'}))
# C23 before: the family that asks for help (escena 20)
E(t({'type': 'npc', 'id': 'act3.npc.garden_parent', 'label': 'Habitante de los Jardines', 'x': 603.2, 'y': F23, 'color': '#FFD8E4', 'style': 'Citizen',
     'h': 1.05, 'hideFlag': DIS, 'lines': [L('Habitante de los Jardines', 'Lo llevamos abajo, a la enfermería. Por favor, si podéis hacer algo...')],
     'repeat': 'Abajo. La enfermería está abajo.'}))
E(t({'type': 'npc', 'id': 'act3.npc.garden_child', 'label': 'Pequeño habitante', 'x': 604.6, 'y': F23, 'color': '#C8D0B8', 'style': 'Citizen',
     'h': .7, 'hideFlag': DIS, 'lines': [L('Pequeño habitante', '... las flores ya no brillan.')], 'repeat': '...'}))
# C24 before: the sick and the one who cares for them
for i, (x, name, line) in enumerate(((606.4, 'Paciente', '... el flujo... quema.'), (609.6, 'Paciente', '...'),
                                     (612.8, 'Paciente dormido', '...'))):
    E(t({'type': 'npc', 'id': 'act3.npc.crisis_patient_%d' % i, 'label': name, 'x': x, 'y': F24, 'color': '#B8C4AC', 'style': 'Citizen', 'h': .8,
         'hideFlag': DIS, 'lines': [L(name, line)], 'repeat': '...'}))
E(t({'type': 'npc', 'id': 'act3.npc.crisis_carer', 'label': 'Cuidadora', 'x': 615.2, 'y': F24, 'color': '#FFD0E8', 'style': 'Healer', 'h': 1.5,
     'hideFlag': DIS, 'lines': [L('Cuidadora', 'Ya no sé qué darles. Lo que antes los sanaba ahora los apaga.')],
     'repeat': 'No hagáis ruido. Duermen poco.'}))
# escena 21: the healing attempt (dialogue of the script; "#" lines are the beats of the scene)
E(t({'type': 'healing_attempt', 'id': 'act3.healing_attempt', 'x': 609.0, 'y': F24, 'x0': 600.6, 'x1': 617.4, 'requiresFlag': 'A3_OriginRevealed',
     'lines': [L('Kael', 'Cero, no sabemos cómo reaccionará.'), L('Cero', 'Están sufriendo por mi culpa.'),
               L('Kael', 'Precisamente por eso debemos detenernos.'), L('Cero', 'No puedo quedarme mirando.'),
               M('pulse'), M('crack'),
               L('Cero', 'Funcionó... ¿Kael?'), L('Kael', 'Aléjate. Ahora.'),
               M('contain'),
               L('Cero', '¡Yo solo quería ayudarlos!'), L('Kael', 'Lo sé. Pero tienes que parar.')]}))
# C22 after: those who could flee (escena 22)
for nid, label, x, color, style, h, lines, rep in (
        ('act3.npc.refugee_carer', 'Cuidadora', 590.4, '#FFD0E8', 'Healer', 1.5,
         [L('Cuidadora', 'Kael los sacó a tiempo. A casi todos.')], 'Respiran. Por ahora, respiran.'),
        ('act3.npc.refugee_patient', 'Paciente', 592.4, '#C8D8B8', 'Citizen', .8, [L('Paciente', '... todavía respiro.')], '...'),
        ('act3.npc.refugee_parent', 'Habitante de los Jardines', 585.2, '#FFD8E4', 'Citizen', 1.05,
         [L('Habitante de los Jardines', 'Lo intentaste. Lo vi. Eso también cuenta.')], 'Seguimos juntos. Es lo que queda.'),
        ('act3.npc.refugee_child', 'Pequeño habitante', 586.4, '#C8D0B8', 'Citizen', .7,
         [L('Pequeño habitante', '¿Por qué brilla verde el suelo?')], '...')):
    E(t({'type': 'npc', 'id': nid, 'label': label, 'x': x, 'y': F22, 'color': color, 'style': style, 'h': h, 'requiresFlag': DIS,
         'lines': lines, 'repeat': rep}))
N = d['enemies'].append
N(t({'kind': 'fragment', 'profile': 'a3_fragment', 'x': 609.0, 'y': F23, 'health': 4, 'zone': 2.0}))   # C23 east, away from the family

# ------------------------------------------------------------------ scenes 19, 20, 22, 23, 24
D = d['dialogues'].append
D(t({'id': 'A3_AfterTruthDialogue', 'x': 578.6, 'y': 36.0, 'w': 1.6, 'h': 8.0, 'requiresFlag': 'A3_OriginRevealed', 'autosave': True, 'lines': [
    L('Cero', '¿Todavía confías en mí?'), L('Kael', 'Confío en que estás intentando hacer lo correcto.'),
    L('Cero', 'No fue lo que pregunté.'), L('Kael', 'Es la respuesta que puedo darte.')]}))
# the echo of the Act II choice (a line, never a branch)
D(t({'id': 'act3.dialogue.echo_regenerated', 'x': 582.2, 'y': 36.0, 'w': 1.6, 'h': 8.0, 'requiresFlag': 'act2.choice.regenerate', 'lines': [
    L('Kael', 'En el bosque elegiste regenerar, y el bosque respiró.'), L('Cero', '¿Y si allí solo tuvimos suerte?')]}))
D(t({'id': 'act3.dialogue.echo_contained', 'x': 582.2, 'y': 36.0, 'w': 1.6, 'h': 8.0, 'requiresFlag': 'act2.choice.contain', 'lines': [
    L('Kael', 'En el bosque elegimos contener. Quizá aquí también debamos hacerlo.'), L('Cero', 'Contener no cura a nadie, Kael.')]}))
D(t({'id': 'A3_WitheredGardensSeen', 'x': 600.4, 'y': 47.6, 'w': 1.6, 'h': 7.0, 'lines': [
    L('Habitante de los Jardines', '¿Venís de los registros? Mi pequeño empeora cada hora. Lo llevamos a la enfermería de abajo.'),
    L('Cero', 'Yo... puedo ayudar. Sé que puedo.'),
    L('Kael', 'Primero entendamos qué le pasa a la ciudad. Contenerlo, estudiarlo... sin dejar a nadie atrás.'),
    L('Cero', 'Mira las membranas, Kael. Estaban sanas cuando llegamos.'), L('Kael', 'Lo sé. Por eso debemos ir con cuidado.')]}))
D(t({'id': SEEN, 'x': 588.2, 'y': 36.0, 'w': 1.8, 'h': 8.0, 'requiresFlag': DIS, 'autosave': True,
     'message': 'Los evacuados descansan en la Calle del Eco. El camino hacia la salida del distrito se abre.', 'lines': [
    L('Cero', 'Si me voy, ¿dejará de extenderse?'), L('Kael', 'No lo sabemos.'),
    L('Cero', 'Entonces quizá debería desaparecer.'), L('Kael', 'Necesitamos respuestas, no otra pérdida.')]}))
D(t({'id': 'A3_ExitConversationSeen', 'x': 631.6, 'y': 42.0, 'w': 1.8, 'h': 8.0, 'requiresFlag': SEEN, 'lines': [
    L('Kael', 'Hay un lugar donde todavía podríamos detenerlo: el Santuario del Pulso.'), L('Cero', '¿Detenerlo... o detenerme?'),
    L('Kael', 'Quiero evitar que vuelvas a hacer daño.'), L('Cero', 'Yo quiero salvar lo que queda.'),
    L('Kael', 'Entonces caminaremos hasta allí. Y encontraremos la verdad que falta.')]}))
D(t({'id': 'Act3Completed', 'sequence': 'reveal', 'x': 645.0, 'y': 42.0, 'w': 1.8, 'h': 8.0, 'focusX': 652.0, 'focusY': 44.0, 'zoom': 7.6,
     'requiresFlag': 'A3_ExitConversationSeen', 'cue': 'FriendshipPhrase', 'autosave': True,
     'message': 'ACTO III COMPLETADO · La Ciudad de Carne', 'lines': [L('Cero', '¿Seguimos juntos?'), L('Kael', 'Por ahora, sí.')]}))
d['objectives'].append(t({'id': 'act3.obj.echo', 'text': 'Sigue por la Calle del Eco', 'x': 586.0, 'y': F22,
                          'doneFlag': 'A3_AfterTruthDialogue', 'requires': 'A3_OriginRevealed'}))
d['objectives'].append(t({'id': 'act3.obj.crisis', 'text': 'Baja a la Enfermería en Crisis', 'x': 609.0, 'y': F24,
                          'doneFlag': DIS, 'requires': 'A3_AfterTruthDialogue'}))
d['objectives'].append(t({'id': 'act3.obj.aftermath', 'text': 'Sigue a los evacuados hasta la Calle del Eco', 'x': 588.2, 'y': F22,
                          'doneFlag': SEEN, 'requires': DIS}))
d['objectives'].append(t({'id': 'act3.obj.exit', 'text': 'Sal del Distrito del Silencio', 'x': 645.0, 'y': F25,
                          'doneFlag': 'Act3Completed', 'requires': SEEN}))

# ------------------------------------------------------------------ dressing: a quiet street, withered gardens, the infirmary
Dec = g['decor'].append
A3, A2 = 'act3/', 'act2/'


def piece(style, x, y, h, flip=1, order=-8, color='#FFFFFF', rot=0.0, req=None, hide=None):
    p = {'type': 'piece', 'style': style, 'x': x, 'y': y, 'h': h, 'order': order, 'scale': flip, 'color': color, 'rot': rot}
    if req: p['requiresFlag'] = req
    if hide: p['hideFlag'] = hide
    Dec(t(p))


def light(x, y, w, color, speed, scale=.85, req=None, hide=None):
    p = {'type': 'light', 'x': x, 'y': y, 'w': w, 'scale': scale, 'color': color, 'speed': speed}
    if req: p['requiresFlag'] = req
    if hide: p['hideFlag'] = hide
    Dec(t(p))


def motes(x, y, w, h, color, count=18, req=None, hide=None):
    p = {'type': 'motes', 'x': x, 'y': y, 'w': w, 'h': h, 'count': count, 'color': color, 'order': -3}
    if req: p['requiresFlag'] = req
    if hide: p['hideFlag'] = hide
    Dec(t(p))


# C22: the shops of the street — lit before, dark after; green membranes and the fallen flower after
for x, style, h, flip in ((581.6, 'lamp_mushroom', 1.6, 1), (590.0, 'lamp_violet', 1.7, -1), (596.4, 'lamp_mushroom', 1.4, -1)):
    piece(A3 + style, x, F22, h, flip, hide=DIS)
    piece(A3 + style, x, F22, h, flip, color='#55604F', req=DIS)
for x, style, h, flip, order in ((585.0, 'capsules', 1.3, 1, -9), (593.6, 'capsules', 1.2, -1, -9), (587.4, 'window_lab', 3.0, 1, -18)):
    piece(A3 + style, x, F22, h, flip, order, hide=DIS)
    piece(A3 + style, x, F22, h, flip, order, color='#4E5A4C', req=DIS)
piece(A3 + 'arch_small', 575.8, F22, 3.4, 1, -16)
for x, y, style, h, flip in ((579.0, 41.9, 'hang_membrane_a', 2.4, 1), (592.0, 41.9, 'hang_membrane_c', 2.2, -1), (596.8, 41.9, 'hang_membrane_b', 2.0, 1)):
    piece(A2 + style, x, y - h, h, flip, -10, '#FFC8D8', hide=DIS)
    piece(A2 + style, x, y - h, h, flip, -10, '#A8F08C', req=DIS)
piece(A2 + 'flora_bulbs', 589.4, F22 + .05, .9, 1, -6, '#D8FFE0', rot=-78.0, req=DIS)      # the luminous flower, fallen
light(589.2, F22 + .4, 3, '#C8FFD0', .5, .6, req=DIS)
light(586.0, 37.5, 22, '#FFB8C8', .35, hide=DIS)
for x, y, w in ((577.4, F22 + .3, 2.0), (583.0, F22 + .3, 1.6), (591.6, F22 + .3, 2.4), (596.6, 33.6, 1.8), (580.0, 40.6, 2.2), (594.0, 40.8, 2.6)):
    light(x, y, w, '#7CFF5A', .22, .55, req=DIS)                # green stains after the disaster
light(586.0, 37.5, 22, '#7FD86A', .2, .6, req=DIS)
motes(586, 36, 22, 8, '#FFD8E4', hide=DIS)
motes(586, 36, 22, 8, '#B8F0A0', 12, req=DIS)
# C23: withered gardens — the flora of the city drained of colour and drooping, stained by green blotches that spread
# from Cero's passage (the camera reveals stains on structures that were healthy: escena 20)
for x, y, style, h, flip, rot in ((587.6, F23, 'flora_mushroom_glow', 1.1, 1, -9.0), (590.6, F23, 'flora_coral', 1.3, -1, 7.0),
                                  (595.8, F23, 'flora_leaf', 1.5, 1, -16.0), (602.0, F23, 'flora_bulbs', 1.0, -1, 12.0),
                                  (607.4, F23, 'flora_coral', 1.4, 1, -6.0), (610.6, F23, 'flora_leaf', 1.2, -1, 18.0),
                                  (593.4, 45.8, 'flora_mushrooms_blue', .8, 1, 0.0), (599.0, 47.8, 'flora_sporeball', .7, -1, -10.0),
                                  (598.4, F23, 'flora_leaf', .9, -1, -24.0), (605.6, F23, 'flora_mushroom', 1.0, 1, 14.0)):
    piece(A2 + style, x, y, h, flip, -8, '#8F8C7C', rot)          # withered: grey-olive, leaning
for x, h, flip in ((589.0, 2.6, 1), (600.0, 2.2, -1), (608.6, 2.4, 1)):
    piece(A2 + 'hang_membrane_d', x, 54.0 - h, h, flip, -10, '#8E9A78')
for x, y, w in ((588.6, F23 + .3, 2.2), (596.6, F23 + .3, 2.6), (603.8, F23 + .3, 1.8), (609.4, F23 + .3, 2.4), (594.0, 46.1, 1.6),
                (600.0, 52.2, 3.0), (586.0, 49.0, 2.0), (611.0, 50.4, 2.2)):
    light(x, y, w, '#7CFF5A', .25, .5)                            # green blotches on floor, terraces and walls
light(600.0, 49.0, 30, '#9DB58A', .3)
motes(600, 48, 30, 8, '#B8E89A', 22)
for x, top, bottom in ((591.8, 54.0, 49.4), (597.0, 54.0, 50.4), (604.2, 54.0, 48.8)):
    Dec(t({'type': 'cord', 'x': x, 'y': top, 'h': top - bottom + .25, 'w': .26, 'order': -7, 'speed': .5, 'color': '#6E7A5C'}))
# C24: the infirmary — warm before, green after (HealingAttempt2D adds the fractures and the blight)
for x, style, h, flip, order in ((604.6, 'capsule_tall', 1.8, 1, -9), (611.0, 'capsule_tall', 1.7, -1, -9), (617.0, 'capsules', 1.3, 1, -9),
                                 (608.0, 'window_lab', 3.4, 1, -18), (614.4, 'window_lab', 3.0, -1, -18)):
    piece(A3 + style, x, F24, h, flip, order, hide=DIS)
    piece(A3 + style, x, F24, h, flip, order, color='#4C5A4A', req=DIS)
piece(A3 + 'lamp_mushroom', 599.6, F24, 1.4, 1, -8, hide=DIS)
light(610.0, 30.5, 22, '#FFC8D8', .4, hide=DIS)
motes(610, 31, 22, 9, '#FFE0E8', hide=DIS)
motes(610, 31, 22, 9, '#A8F090', 26, req=DIS)
for x, h, flip in ((603.0, 2.4, 1), (612.6, 2.8, -1), (619.6, 2.2, 1)):
    piece(A2 + 'hang_membrane_a', x, 42.0 - h, h, flip, -10, '#FFC8D8', hide=DIS)
    piece(A2 + 'hang_membrane_a', x, 42.0 - h, h, flip, -10, '#9FF07E', req=DIS)
# C25: the exit — the city behind, the unstable pulses ahead
piece(A3 + 'far_city', 637.0, 40.6, 7.0, -1, -30, '#C8D8C0')
piece(A3 + 'window_lab', 652.0, F25, 6.2, 1, -24, '#FFB0B8')
piece(A3 + 'lamp_violet', 629.6, F25, 1.6, 1, -8)
piece(A3 + 'pillar_ledge', 648.4, F25, 3.6, -1, -14)
for x, y, w, color, speed in ((652.0, 44.0, 12, '#FF5C78', 1.6), (652.0, 41.0, 6, '#FF8FA0', 2.3), (636.0, 45.0, 26, '#B7D88C', .3)):
    light(x, y, w, color, speed)
motes(640, 44, 28, 10, '#FFD0D8', 16)
for x, top, bottom in ((585.2, 54.0, 46.6), (606.2, 54.0, 47.0), (613.6, 42.0, 34.4), (619.2, 42.0, 36.4), (633.6, 50.0, 40.6), (635.4, 50.0, 40.6)):
    Dec(t({'type': 'cord', 'x': x, 'y': top, 'h': top - bottom + .25, 'w': .3, 'order': -7, 'speed': 1.0, 'color': '#8FB07A'}))

open(path, 'w', encoding='utf-8', newline='\n').write(json.dumps(d, indent=1, ensure_ascii=False))
print('act3 zone E authored:', len(rooms), 'rooms')
