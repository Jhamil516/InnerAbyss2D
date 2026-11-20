"""Acto II — Bosque Respirante, zona C (Membranas Marchitas: C01–C05). Run after zones A and B.
Idempotent: elements tagged "_src": "act2c" are removed before re-adding.
Design: 09_docs/Acto_2/INNER_ABYSS_Acto_II_Guion_y_Diseno_Produccion.md §2 Zona C, §3 escenas 09–14.
East of the Puente de Membranas (B05) at the bridge height: C01 first withering; C02 the infected focus
awakens Cero's Infiltración and an emerald veil only Cero can pass; C03 the immune station awakens Kael's
Corte purificador and a crust only he can clean; C04 a Sincronía puzzle (Cero infiltrates the high conduit,
Kael purifies the floor crust, both open the twin sphincter with F). C05 lies below (drop between C02 and
C03): Sira's echo, rewards and a shortcut west to the Mirador (B04) through a sword veil.
usage: python author_act2_zone_c.py <path to SC_Act1_Prototype.json>"""
import json, sys

path = sys.argv[1]
d = json.loads(open(path, encoding='utf-8').read())
g = d['geometry']
TAG = 'act2c'
F = 27.2            # bridge / zone C floor
LOW = 18.6          # C05 and the shortcut corridor floor (= Mirador floor)
INF = 'cero.infiltration'
CUT = 'kael.purifying_cut'


def strip(lst):
    return [x for x in (lst or []) if not (isinstance(x, dict) and x.get('_src') == TAG)]


def t(x):
    x['_src'] = TAG
    return x


for key in ('solids', 'platforms', 'movers', 'currents', 'decor', 'doors', 'killZones', 'gates'):
    g[key] = strip(g.get(key))
g['cave']['carves'] = strip(g['cave']['carves'])
for key in ('areas', 'rooms', 'links', 'entries', 'dialogues', 'objectives', 'enemies'):
    d[key] = strip(d.get(key))

# ------------------------------------------------------------------ region: the forest withers east of the bridge
for a in d['areas']:
    if a['id'] == 'act2.area.roots':
        a['maxX'] = 178.6
d['areas'].append(t({'id': 'act2.area.withered', 'name': 'Membranas Marchitas', 'minX': 178.6, 'maxX': 300,
                     'color': '#8FB0A8', 'rockTint': '#EEF6E4', 'terrain': 'act2', 'backdropMix': 0.8, 'tendrils': '#9CC07A'}))
for s in d['sectors']:
    if s['id'] == 'act2.sector.forest':
        s['w'] = 146

# ------------------------------------------------------------------ rooms and links
rooms = [
    ('c01', 'Linde Marchito', 178.6, 192.0, 26.4, 32.4),
    ('c02', 'Velo Esmeralda', 192.0, 205.8, 26.4, 32.2),
    ('c03', 'Puesto de Intervención', 205.8, 216.0, 26.4, 32.2),
    ('c04', 'Pulmón de las Sombras', 216.0, 229.0, 26.4, 32.2),
    ('c05', 'Tejido Silencioso', 172.4, 216.0, 16.0, 24.6),
]
for rid, name, x0, x1, y0, y1 in rooms:
    d['rooms'].append(t({'id': rid, 'name': name, 'area': 'roots', 'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1}))
for a, b, kind, flag in (('b05', 'c01', 'path', None), ('c01', 'c02', 'path', None), ('c02', 'c03', 'path', None),
                         ('c03', 'c04', 'path', None), ('c02', 'c05', 'vertical', None), ('c05', 'b04', 'shortcut', 'act2.gate.silent_shortcut')):
    link = {'a': a, 'b': b, 'kind': kind}
    if flag: link['requiresFlag'] = flag
    d['links'].append(t(link))

# ------------------------------------------------------------------ ground (gap 204–205.8 drops to C05), ledges, gates
S = g['solids'].append
S(t({'x0': 178.6, 'x1': 204.0, 'top': F, 'bottom': 24.6}))
S(t({'x0': 205.8, 'x1': 229.4, 'top': F, 'bottom': 24.6}))
S(t({'x0': 172.4, 'x1': 216.0, 'top': LOW, 'bottom': 15.6}))            # C05 + corridor west to the Mirador
P = g['platforms'].append
for x0, x1, top, kind in ((217.2, 220.4, 30.6, 'membrane'), (220.8, 223.2, 30.6, 'nodule'),     # C04 high conduit (veil between)
                          (206.2, 208.6, 21.4, 'nodule'), (203.2, 205.5, 24.2, 'branch')):       # C05 climb back up the gap
    P(t({'x0': x0, 'x1': x1, 'top': top, 'kind': kind}))
G = g['gates'].append
G(t({'id': 'act2.gate.emerald_veil', 'kind': 'dense', 'x': 200.5, 'y': F, 'h': 4.8, 'w': 1.0}))
G(t({'id': 'act2.gate.intervention_crust', 'kind': 'cyst', 'x': 214.0, 'y': F, 'h': 4.8, 'w': 0.9}))
G(t({'id': 'act2.gate.shadow_veil', 'kind': 'dense', 'x': 220.6, 'y': 30.6, 'h': 1.6, 'w': 0.8}))
G(t({'id': 'act2.gate.shadow_crust', 'kind': 'cyst', 'x': 223.6, 'y': F, 'h': 4.8, 'w': 0.9}))
G(t({'id': 'act2.gate.twin_sphincter', 'kind': 'sync', 'x': 226.8, 'y': F, 'h': 4.8, 'w': 1.0,
     'requires': 'act2.gate.shadow_veil&act2.gate.shadow_crust',
     'hint': 'El esfínter gemelo late débil: Cero debe infiltrar el conducto alto y Kael purificar la costra.'}))
G(t({'id': 'act2.gate.silent_shortcut', 'kind': 'veil', 'x': 176.0, 'y': LOW, 'h': 4.6, 'w': 0.8}))
for x0, x1, y0, y1, rnd in ((178.6, 205.8, 26.8, 32.2, 1.8), (205.8, 229.4, 26.8, 32.2, 1.6), (172.2, 216.2, 18.4, 23.6, 1.8),
                            (203.0, 206.0, 23.4, 27.4, 0.5)):
    g['cave']['carves'].append(t({'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1, 'round': rnd}))

# ------------------------------------------------------------------ entries
E = d['entries'].append
E(t({'type': 'checkpoint', 'id': 'act2.cp.withered', 'x': 180.4, 'y': F}))
E(t({'type': 'checkpoint', 'id': 'act2.cp.intervention', 'x': 207.0, 'y': F}))
E(t({'type': 'checkpoint', 'id': 'act2.cp.silent', 'x': 199.0, 'y': LOW}))
E(t({'type': 'node_energy', 'id': 'act2.node.intervention', 'x': 211.6, 'y': F}))
E(t({'type': 'mutagen', 'id': 'act2.mutagen.conduit', 'x': 222.2, 'y': 31.8, 'amount': 2}))
E(t({'type': 'mutagen', 'id': 'act2.mutagen.silent', 'x': 186.0, 'y': 19.8, 'amount': 2}))
E(t({'type': 'node_health', 'id': 'act2.node.silent', 'x': 212.0, 'y': LOW}))
E(t({'type': 'capacity_health', 'id': 'act2.capacity.silent', 'x': 214.6, 'y': 19.9}))
E(t({'type': 'blocked', 'id': 'act2.block.d01', 'label': 'Antesala de las Raíces', 'x': 229.0, 'y': 28.4}))

d['enemies'].append(t({'kind': 'fragment', 'x': 187.4, 'y': F, 'health': 5, 'zone': 2.6, 'variant': 'agile'}))
d['enemies'].append(t({'kind': 'parasite', 'x': 211.0, 'y': 30.0, 'zone': 2.0, 'health': 3}))
d['enemies'].append(t({'kind': 'fragment', 'x': 193.0, 'y': LOW, 'health': 5, 'zone': 2.6}))

# ------------------------------------------------------------------ scenes 09–14 (diálogo propuesto del guion)
L = lambda s, x: {'speaker': s, 'text': x}
D = d['dialogues'].append
D(t({'id': 'act2.dialogue.withered', 'x': 181.6, 'y': 29.0, 'w': 1.6, 'h': 3.6, 'lines': [
    L('Cero', 'Las membranas están apagándose.'), L('Kael', 'No había visto este patrón.'),
    L('Cero', 'Podemos arreglarlo.'), L('Kael', 'Primero debemos entender qué está ocurriendo.')]}))
D(t({'id': 'act2.dialogue.focus', 'x': 195.6, 'y': 29.0, 'w': 1.8, 'h': 3.6, 'unlockPower': INF, 'autosave': True,
     'message': 'Infiltración despertada: Cero atraviesa los velos infectados marcados al tocarlos.', 'lines': [
    L('Cero', 'Siento que puedo pasar... como si el tejido me reconociera.'), L('Kael', 'No me gusta cómo responde a ti.'),
    L('Cero', 'Pero puede ayudarnos a llegar al otro lado.'), L('Kael', 'Úsalo con cuidado.')]}))
D(t({'id': 'act2.dialogue.intervention', 'x': 207.8, 'y': 29.0, 'w': 1.6, 'h': 3.6, 'unlockPower': CUT, 'autosave': True,
     'message': 'Corte purificador despertado: Kael (2 y Q) limpia costras infectadas. Cuesta 2 de energía.', 'lines': [
    L('Kael', 'Estas defensas responden a nuestra presencia.'), L('Cero', 'Tu espada está brillando.'),
    L('Kael', 'Es una intervención. Debería neutralizar barreras enfermas.'), L('Cero', 'Entonces tú puedes abrir un camino y yo otro.'),
    L('Kael', 'Mientras recordemos para qué lo hacemos.')]}))
D(t({'id': 'act2.dialogue.false_healing', 'x': 210.6, 'y': 29.0, 'w': 1.6, 'h': 3.6, 'requiresFlag': 'act2.dialogue.intervention', 'lines': [
    L('Cero', 'Mira, recuperó el color.'), L('Kael', 'Durante un momento, sí...'),
    L('Cero', 'Tal vez pueda ayudar de verdad.'), L('Kael', 'No lo sabemos aún. No te apresures.')]}))
D(t({'id': 'act2.dialogue.synchrony', 'x': 228.2, 'y': 29.0, 'w': 1.2, 'h': 3.6, 'grantFlag': 'act2.synchrony_solved', 'autosave': True, 'lines': [
    L('Cero', '¡Lo hicimos al mismo tiempo!'), L('Kael', 'Porque sabía dónde estarías.'), L('Cero', '¿Confías tanto en mí?'),
    L('Kael', 'Más de lo que debería... según Daren.'), L('Cero', 'Entonces habrá que demostrarle que se equivoca.')]}))
D(t({'id': 'act2.dialogue.silent_echo', 'x': 200.0, 'y': 20.4, 'w': 2.0, 'h': 3.4, 'lines': [
    L('Sira', 'Algunas heridas no aparecen donde comenzó el daño.'),
    L('Cero', '¿Sira? ...No. Es solo el eco de este tejido.')]}))
d['objectives'].append(t({'id': 'act2.obj.withered', 'text': 'Atraviesa las Membranas Marchitas', 'x': 226.8, 'y': F,
                          'doneFlag': 'act2.synchrony_solved', 'requires': 'act2.mirador'}))

# ------------------------------------------------------------------ dressing: withering lung (kit = transitional art)
Dec = g['decor'].append
for x, y, h, par, order, style, col in ((186.0, 30.5, 9.0, .30, -60, 'tree_crystal_a', '#9DB49CC0'), (201.0, 30.0, 7.0, .34, -61, 'arch_bridge', '#94A8A0C0'),
                                        (214.0, 31.0, 9.0, .30, -62, 'arch_great', '#8CA49CC0'), (205.0, 22.0, 8.0, .34, -60, 'tree_crystal_b', '#9AAEA8C0')):
    Dec(t({'type': 'landmark', 'style': 'act2/' + style, 'x': x, 'y': y, 'h': h, 'scale': par, 'order': order, 'color': col}))
for x, y, h, style, flip, col in ((182.6, F, 1.1, 'flora_leaf', 1, '#D8F0B8'), (189.5, F, 1.0, 'flora_crystal', -1, '#C8F0A0'),
                                  (195.6, F, 1.6, 'flora_sporeball', 1, '#B8FF80'), (207.6, F, 1.8, 'flora_leaf', -1, '#B8F6FF'),
                                  (210.4, F, 1.1, 'flora_coral', 1, '#D0F0B0'), (218.4, F, 1.0, 'flora_bulbs', 1, '#C0F890'),
                                  (180.0, LOW, 1.0, 'flora_mushrooms_blue', 1, '#D0F0C0'), (207.0, LOW, 1.2, 'flora_mushroom', -1, '#C8E8A8')):
    Dec(t({'type': 'piece', 'style': 'act2/' + style, 'x': x, 'y': y, 'h': h, 'order': 3, 'scale': flip, 'color': col}))
for x, y, h, style in ((184.0, 30.4, 1.7, 'hang_membrane_c'), (198.0, 30.0, 1.6, 'hang_membrane_a'), (219.0, 30.2, 1.5, 'hang_membrane_b')):
    Dec(t({'type': 'piece', 'style': 'act2/' + style, 'x': x, 'y': y, 'h': h, 'order': -20, 'color': '#C8E0A8'}))
for x, y, w, h, color in ((185, 29.5, 13, 5, '#D8FFB0'), (199, 29.5, 12, 5, '#C8FF90'), (212, 29.5, 12, 5, '#B8FFF0'), (222, 29.5, 12, 5, '#D8FFB0'),
                          (194, 21.0, 40, 5, '#E0FFD0')):
    Dec(t({'type': 'motes', 'x': x, 'y': y, 'w': w, 'h': h, 'count': 12, 'color': color, 'order': -3}))
for x, y, w, color in ((195.6, 29.5, 5, '#A4EC60'), (207.6, 29.5, 5, '#63DCD8'), (222.0, 29.5, 8, '#A4EC60'), (200.0, 20.5, 10, '#9AE8C8')):
    Dec(t({'type': 'light', 'x': x, 'y': y, 'w': w, 'scale': 0.7, 'color': color, 'speed': 0.5}))

open(path, 'w', encoding='utf-8', newline='\n').write(json.dumps(d, indent=1, ensure_ascii=False))
print('zone C authored:', len(rooms), 'rooms')
