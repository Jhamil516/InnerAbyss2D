"""Acto III — Ciudad de Carne, increment 1: Puertas de la Ciudad (C01–C05) and the Plaza de los Filamentos (C06).
Run after the Act II scripts (zones A → B → C → D, then author_act2_enemies.py).
Idempotent: elements tagged "_src": "act3a" are removed before re-adding.
Design: 09_docs/acto_3/INNER_ABYSS_Acto_III_Guion_Mapa_Claude.md §2 (rooms, graph), §5 escenas 01–05.
East of the Membrana de la Elección (D04), the conduit opens on the city:
  C01 Membrana de Ingreso  floor 27.2 — the portal, the first view of the city; a shaft drops to C05
  C05 Cámara del Retorno   floor 21.6 — sanctuary under C01; a pulsing lift climbs back to C01 (loop C01↔C05)
  C02 Pórtico de Vigilancia floor 31.2 — guards recognise Kael; a breach in its vault climbs to C04
  C03 Ascensor Arterial    21.6 → 37.4 — a pulsing lift and a climbing route; valve shortcut to C05 (loop C05↔C03)
  C04 Pasarela de Tránsito  ~37.4–39 — vascular bridges over the plaza; the way on to C09 (later)
  C06 Plaza de los Filamentos floor 29.4 — hub: sanctuary, citizens, porters; on to C07/C08 (zone B)
Loops: C01↔C05↔C03 (lower), C02↔C04↔C03 (upper).
usage: python author_act3_zone_a.py <path to SC_Act1_Prototype.json>"""
import json, sys

path = sys.argv[1]
d = json.loads(open(path, encoding='utf-8').read())
g = d['geometry']
TAG = 'act3a'
F1, F5, F2, F4, F6 = 27.2, 21.6, 31.2, 37.4, 29.4     # floors: C01, C05/C03 bottom, C02, C04 bridges, C06


def strip(lst):
    return [x for x in (lst or []) if not (isinstance(x, dict) and x.get('_src') == TAG)]


def t(x):
    x['_src'] = TAG
    return x


for key in ('solids', 'platforms', 'movers', 'decor', 'doors', 'gates', 'valves', 'killZones'):
    g[key] = strip(g.get(key))
g['cave']['carves'] = strip(g['cave']['carves'])
for key in ('areas', 'rooms', 'links', 'entries', 'dialogues', 'objectives', 'enemies', 'sectors'):
    d[key] = strip(d.get(key))

# ------------------------------------------------------------------ open the end of the Act II conduit
g['solids'] = [s for s in g['solids'] if not (s.get('_src') == 'act2d' and abs(s['x0'] - 306.0) < .01 and abs(s['x1'] - 307.6) < .01)]
d['entries'] = [e for e in d['entries'] if e.get('id') != 'act2.block.act3']
d['dialogues'] = [x for x in d['dialogues'] if x.get('id') != 'act2.act3_threshold']

# ------------------------------------------------------------------ regions and sector
for a in d['areas']:
    if a['id'] == 'act2.area.spores':
        a['maxX'] = 307.6
d['areas'].append(t({'id': 'act3.area.gates', 'name': 'Puertas de la Ciudad', 'minX': 307.6, 'maxX': 347.0,
                     'color': '#DB6D87', 'rockTint': '#FFE4EA', 'terrain': 'act3', 'backdropMix': 0.8, 'tendrils': '#C85A78'}))
d['areas'].append(t({'id': 'act3.area.districts', 'name': 'Distritos Orgánicos', 'minX': 347.0, 'maxX': 460.0,
                     'color': '#E8B98C', 'rockTint': '#FFEADF', 'terrain': 'act3', 'backdropMix': 0.75, 'tendrils': '#D27A80'}))
d['sectors'].append(t({'id': 'act3.sector.city', 'name': 'Ciudad de Carne', 'coreId': 'act3.core.city', 'x': 306, 'y': 16, 'w': 70, 'h': 31}))

# ------------------------------------------------------------------ rooms and links (stable IDs C01…C25 → a3c01…)
rooms = [
    ('a3c01', 'C01 · Membrana de Ingreso', 307.6, 323.0, 26.4, 36.0),
    ('a3c05', 'C05 · Cámara del Retorno', 307.6, 323.0, 21.0, 26.2),
    ('a3c02', 'C02 · Pórtico de Vigilancia', 323.0, 337.0, 30.6, 36.2),
    ('a3c03', 'C03 · Ascensor Arterial', 323.0, 347.0, 21.0, 37.4),
    ('a3c04', 'C04 · Pasarela de Tránsito', 323.0, 373.0, 37.0, 44.6),
    ('a3c06', 'C06 · Plaza de los Filamentos', 347.0, 373.0, 28.8, 37.0),
]
for rid, name, x0, x1, y0, y1 in rooms:
    d['rooms'].append(t({'id': rid, 'name': name, 'area': 'city', 'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1}))
for a, b, kind, flag in (('d04', 'a3c01', 'path', 'act2.complete'), ('a3c01', 'a3c05', 'vertical', None), ('a3c01', 'a3c02', 'path', None),
                         ('a3c02', 'a3c03', 'path', None), ('a3c02', 'a3c04', 'vertical', None), ('a3c03', 'a3c04', 'vertical', None),
                         ('a3c03', 'a3c06', 'path', None), ('a3c05', 'a3c03', 'shortcut', 'a3.valve.return'), ('a3c04', 'a3c06', 'vertical', None)):
    link = {'a': a, 'b': b, 'kind': kind}
    if flag: link['requiresFlag'] = flag
    d['links'].append(t(link))

# ------------------------------------------------------------------ tissue: floors, walls, vaults
S = lambda x0, x1, top, bottom: g['solids'].append(t({'x0': x0, 'x1': x1, 'top': top, 'bottom': bottom}))
# bedrock: floor of C05, the shortcut corridor and the bottom of C03; the Canal del Pulso (C10, zone B) runs under it.
# Openings: C05→C10 (318.8–320.8), the canal hatch under C03 (342.9–345.1) and C07→C10 (362–364.4).
for x0, x1 in ((309.0, 318.8), (320.8, 342.9), (345.1, 362.0), (364.4, 372.0)):
    S(x0, x1, F5, 20.4)
S(306.0, 309.0, 26.2, F5)          # C05 west wall (the D04 floor continues above it)
S(306.0, 316.0, F1, 26.2)          # C01 floor, west of the shaft (continues the D04 floor)
S(318.4, 323.0, F1, 26.2)          # C01 floor, east of the shaft
S(323.0, 337.0, F2, 26.4)          # C02 floor / vault of the corridor to C03
S(323.0, 327.0, F4, 36.2)          # C02 vault, west of the breach
S(329.4, 337.0, F4, 36.2)          # C02 vault, east of the breach
S(306.0, 323.0, 37.6, 36.0)        # C01 sky membrane (closed: the view of the city is behind it)
S(347.0, 360.0, F6, F5)            # C06 floor and the east wall of the shaft below it
S(360.0, 370.2, F6, 27.8)          # C06 floor over the Barrio de los Portadores (C07, zone B) …
S(372.4, 374.0, F6, 27.8)          # … with a drop into it at 370.2–372.4
S(323.0, 374.0, 46.0, 44.6)        # the city's upper vault
S(321.0, 323.0, 46.0, 37.4)        # C04 west wall (above the closed sky of C01)
P = lambda x0, x1, top, kind: g['platforms'].append(t({'x0': x0, 'x1': x1, 'top': top, 'kind': kind}))
P(319.6, 322.6, 29.2, 'nodule')    # C01 → C02 step
P(330.4, 333.2, 33.3, 'membrane')  # C02: up to the breach in the vault
P(327.4, 329.2, 35.3, 'membrane')  # C02: under the breach → C04
P(337.0, 338.3, F4, 'membrane')    # C04 bridge over the lift shaft, west of the lift lane
P(340.7, 347.0, F4, 'membrane')    # … and east of it: the lift rises flush with the walkway
for x0, x1, top in ((344.6, 346.9, 23.8), (342.2, 344.2, 25.8), (344.8, 346.9, 27.8),     # climbing route beside the lift
                    (344.6, 346.6, 31.4), (341.6, 343.6, 33.4), (344.6, 346.6, 35.4)):
    P(x0, x1, top, 'nodule')
for x0, x1, top in ((349.0, 353.0, 38.2), (355.0, 359.0, 39.0), (361.0, 365.0, 38.4), (367.0, 372.6, 37.8)):   # vascular bridges (C04)
    P(x0, x1, top, 'membrane')
P(351.0, 353.6, 33.2, 'nodule')    # C06 → C04 climb (plaza balconies)
P(348.6, 350.8, 35.6, 'membrane')
g['movers'].append(t({'id': 'act3.mover.return_lift', 'x0': 316.2, 'y0': 22.0, 'x1': 316.2, 'y1': 27.2, 'w': 2.0, 'speed': 1.2, 'pause': 1.4}))
g['movers'].append(t({'id': 'act3.mover.arterial_lift', 'x0': 338.5, 'y0': 22.0, 'x1': 338.5, 'y1': 37.4, 'w': 2.0, 'speed': 1.5, 'pause': 1.6}))
g['doors'].append(t({'id': 'act3.door.return_shortcut', 'x': 330.0, 'y': F5, 'w': 1.2, 'h': 4.6, 'flags': ['a3.valve.return'],
                     'label': 'Una compuerta arterial cerrada. Se abre desde el ascensor.',
                     'openMessage': 'La compuerta arterial se abre: atajo hacia la Cámara del Retorno.'}))
g.setdefault('valves', []).append(t({'id': 'a3.valve.return', 'x': 342.6, 'y': F5, 'label': 'Girar la válvula arterial',
                                     'message': 'El flujo cambia de rumbo: la compuerta hacia la Cámara del Retorno se abre.'}))
for x0, x1, y0, y1, rnd in ((307.4, 323.2, 26.8, 36.0, 2.2), (309.0, 323.2, 21.6, 26.2, 1.4), (323.0, 337.2, 31.6, 36.2, 1.6),
                            (323.0, 337.2, 21.6, 26.4, 1.0), (337.0, 347.0, 21.6, 37.4, 1.4), (323.0, 373.2, 37.4, 44.6, 2.0),
                            (347.0, 373.2, 29.8, 37.4, 2.4)):
    g['cave']['carves'].append(t({'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1, 'round': rnd}))

# ------------------------------------------------------------------ entries
E = d['entries'].append
E(t({'type': 'checkpoint', 'id': 'act3.cp.ingress', 'x': 310.6, 'y': F1}))
E(t({'type': 'sanctuary', 'id': 'act3.sanctuary.return', 'label': 'Cámara del Retorno', 'x': 312.4, 'y': F5, 'style': 'shrine_petals'}))
E(t({'type': 'checkpoint', 'id': 'act3.cp.portico', 'x': 324.6, 'y': F2}))
E(t({'type': 'checkpoint', 'id': 'act3.cp.walkway', 'x': 334.0, 'y': F4}))
E(t({'type': 'sanctuary', 'id': 'act3.sanctuary.plaza', 'label': 'Plaza de los Filamentos', 'x': 359.0, 'y': F6, 'style': 'shrine_petals'}))
E(t({'type': 'node_health', 'id': 'act3.node.return', 'x': 322.4, 'y': F5}))
E(t({'type': 'mutagen', 'id': 'act3.mutagen.walkway', 'x': 357.0, 'y': 40.2, 'amount': 2}))
E(t({'type': 'mutagen', 'id': 'act3.mutagen.shaft', 'x': 342.6, 'y': 34.4, 'amount': 1}))

L = lambda s, x: {'speaker': s, 'text': x}
# C02: the portico guards (escena 02 is the trigger below; afterwards each guard keeps a short line)
E(t({'type': 'npc', 'id': 'act3.npc.guard_arch', 'label': 'Guardián del Pórtico', 'x': 333.4, 'y': F2, 'color': '#FFD0D8',
     'style': 'CityGuard', 'h': 1.95, 'lines': [L('Guardián del Pórtico', 'El pórtico vigila los conductos de control. Nadie los toca sin permiso.')],
     'repeat': 'Kael responde por ti. Que así siga.'}))
E(t({'type': 'npc', 'id': 'act3.npc.guard_post', 'label': 'Vigía', 'x': 335.6, 'y': F2, 'color': '#FFD0D8', 'style': 'CityGuard', 'h': 1.85,
     'lines': [L('Vigía', 'Han desaparecido muestras de los archivos bajos. Nadie sabe quién.'), L('Kael', '¿Desde cuándo?'),
               L('Vigía', 'Desde que el bosque empezó a toser.')], 'repeat': 'Mantén a tu acompañante cerca, Kael.'}))
# C06: citizens with their own routines (escena 03 microinteracciones)
E(t({'type': 'npc', 'id': 'act3.npc.porter_a', 'label': 'Portadora', 'x': 352.0, 'y': F6, 'color': '#FFE0E6', 'style': 'Citizen', 'h': 1.0,
     'x0': 350.4, 'x1': 357.6, 'lines': [L('Portadora', 'Nutrientes para las viviendas altas. Si se detiene el flujo, se detiene todo.'),
                                          L('Cero', '¿Cada día?'), L('Portadora', 'Cada latido.')], 'repeat': '¡Cuidado, que voy cargada!'}))
E(t({'type': 'npc', 'id': 'act3.npc.porter_b', 'label': 'Portador', 'x': 368.0, 'y': F6, 'color': '#F8D8E8', 'style': 'Citizen', 'h': .9,
     'x0': 363.6, 'x1': 370.4, 'lines': [L('Portador', 'Antes cargábamos el doble. Ahora algunos ya no se levantan del lecho.'),
                                          L('Kael', '¿Enfermos?'), L('Portador', 'Cansados, dicen. Yo no lo creo.')], 'repeat': 'El flujo no espera.'}))
E(t({'type': 'npc', 'id': 'act3.npc.weaver', 'label': 'Tejedora de Filamentos', 'x': 362.6, 'y': F6, 'color': '#FFE8D0', 'style': 'Citizen', 'h': 1.15,
     'lines': [L('Tejedora de Filamentos', 'Estos filamentos llevan noticias de un distrito a otro. Hoy tiemblan más de lo normal.'),
               L('Cero', '¿Qué dicen?'), L('Tejedora de Filamentos', 'Que el organismo está asustado. Y que nadie sabe de qué.')],
     'repeat': 'Escucha los filamentos: nunca mienten, solo se adelantan.'}))

# ------------------------------------------------------------------ scenes 01, 02, 03, 05
D = d['dialogues'].append
D(t({'id': 'A3_ArrivalSeen', 'x': 309.2, 'y': 28.8, 'w': 1.6, 'h': 3.6, 'autosave': True, 'lines': [
    L('Cero', 'Pensé que el bosque era enorme... pero esto...'), L('Kael', 'Ciudad de Carne. Aquí se reúnen los caminos del organismo.'),
    L('Cero', '¿Aquí encontraremos respuestas?'), L('Kael', 'Si existen, será aquí.')]}))
D(t({'id': 'A3_CityEntryAuthorized', 'x': 327.0, 'y': 32.8, 'w': 1.6, 'h': 3.4, 'autosave': True, 'lines': [
    L('Guardián del Pórtico', 'Kael. Tu presencia está autorizada. Tu acompañante... no figura en los registros.'),
    L('Kael', 'Está bajo mi responsabilidad.'),
    L('Guardián del Pórtico', 'Han ocurrido irregularidades. Ningún visitante debe tocar los conductos de control.'),
    L('Cero', 'Solo queremos ayudar.')]}))
D(t({'id': 'act3.dialogue.city_works', 'x': 348.6, 'y': 31.0, 'w': 1.6, 'h': 3.4, 'requiresFlag': 'A3_CityEntryAuthorized', 'lines': [
    L('Cero', 'Cada uno parece saber qué debe hacer.'), L('Kael', 'Eso mantiene vivo un organismo.')]}))
D(t({'id': 'A3_CityHubVisited', 'x': 357.2, 'y': 31.0, 'w': 1.6, 'h': 3.4, 'autosave': True, 'lines': [
    L('Cero', 'Aquí también tienen un hogar.'), L('Kael', 'Cada región tiene algo que perder.'),
    L('Cero', 'No dejaremos que les ocurra nada.'), L('Kael', '... Lo intentaremos.')]}))
d['objectives'].append(t({'id': 'act3.obj.portico', 'text': 'Entra en la Ciudad de Carne por el Pórtico de Vigilancia', 'x': 327.0, 'y': F2,
                          'doneFlag': 'A3_CityEntryAuthorized', 'requires': 'act2.complete'}))
d['objectives'].append(t({'id': 'act3.obj.plaza', 'text': 'Llega a la Plaza de los Filamentos', 'x': 357.2, 'y': F6,
                          'doneFlag': 'A3_CityHubVisited', 'requires': 'A3_CityEntryAuthorized'}))

# ------------------------------------------------------------------ dressing: a living city, not a red corridor
Dec = g['decor'].append
A3 = 'act3/'
# far: the city itself (bridges, spires and domes) seen from the ingress, slow parallax
Dec(t({'type': 'landmark', 'style': A3 + 'far_city', 'x': 330.0, 'y': 31.0, 'h': 13.0, 'scale': .16, 'order': -72, 'color': '#D8A0B8B0'}))
Dec(t({'type': 'landmark', 'style': A3 + 'far_city', 'x': 366.0, 'y': 33.0, 'h': 11.0, 'scale': .2, 'order': -71, 'color': '#C890A8A0'}))
# C01: the ingress portal (Membrana de Ingreso) and the first lamps
# the ingress portal: its left root stands on the line where the forest tissue becomes city tissue (x ≈ 307.9),
# drawn in front of the floor's lip so the change of colours happens inside it
Dec(t({'type': 'piece', 'style': A3 + 'gate_cave', 'x': 311.6, 'y': 25.7, 'h': 7.3, 'order': -1, 'scale': 1, 'color': '#F0C8D4'}))
Dec(t({'type': 'piece', 'style': A3 + 'lamp_mushroom', 'x': 314.4, 'y': F1, 'h': 2.2, 'order': -6, 'scale': 1, 'color': '#FFE0E8'}))
Dec(t({'type': 'piece', 'style': A3 + 'ledge_drip', 'x': 321.0, 'y': 34.4, 'h': 1.4, 'order': -30, 'scale': 1, 'color': '#C88AA0'}))
# C05: the return chamber (teal light, crystal growth)
Dec(t({'type': 'piece', 'style': A3 + 'crystal_cluster', 'x': 310.6, 'y': F5, 'h': 1.3, 'order': -4, 'scale': 1, 'color': '#E8FFFF'}))
Dec(t({'type': 'piece', 'style': A3 + 'capsule_tall', 'x': 321.6, 'y': F5, 'h': 1.9, 'order': -6, 'scale': 1, 'color': '#E0FFFF'}))
# C02: the portico arch of hardened flesh between violet lamps
Dec(t({'type': 'piece', 'style': A3 + 'gate_cave', 'x': 330.2, 'y': F2 - .1, 'h': 4.9, 'order': -18, 'scale': -1, 'color': '#D8A8B8'}))
for x in (324.2, 336.2):
    Dec(t({'type': 'piece', 'style': A3 + 'lamp_violet', 'x': x, 'y': F2, 'h': 2.1, 'order': -8, 'scale': 1, 'color': '#FFFFFF'}))
# C03: the arterial shaft (drips, capsules, a cold surgical light down the lift)
Dec(t({'type': 'piece', 'style': A3 + 'ledge_drip', 'x': 342.0, 'y': 30.0, 'h': 1.6, 'order': -32, 'scale': -1, 'color': '#B07890'}))
Dec(t({'type': 'piece', 'style': A3 + 'capsules', 'x': 336.0, 'y': F5, 'h': 1.8, 'order': -6, 'scale': 1, 'color': '#F0FFFF'}))
# C06: the plaza — warm village light, mushroom lamps, a flesh bridge and an arch in the back
for x, style, h, flip in ((355.0, 'lamp_mushroom', 2.5, 1), (370.6, 'lamp_mushroom', 2.2, -1), (365.8, 'capsules', 1.6, 1)):
    Dec(t({'type': 'piece', 'style': A3 + style, 'x': x, 'y': F6, 'h': h, 'order': -6, 'scale': flip, 'color': '#FFF0EC'}))
Dec(t({'type': 'piece', 'style': A3 + 'bridge_flesh', 'x': 361.0, 'y': 33.6, 'h': 1.6, 'order': -34, 'scale': 1, 'color': '#B88098'}))
Dec(t({'type': 'piece', 'style': A3 + 'arch_small', 'x': 368.6, 'y': F6, 'h': 2.2, 'order': -22, 'scale': 1, 'color': '#C890A0'}))
Dec(t({'type': 'piece', 'style': A3 + 'pillar_ledge', 'x': 349.0, 'y': F6, 'h': 3.4, 'order': -26, 'scale': -1, 'color': '#B08098'}))
# C04: walkway pillars and lamps hanging from the vault
Dec(t({'type': 'piece', 'style': A3 + 'lamp_violet', 'x': 370.4, 'y': 37.8, 'h': 1.8, 'order': -8, 'scale': 1, 'color': '#FFFFFF'}))
Dec(t({'type': 'piece', 'style': A3 + 'pillar_ledge', 'x': 358.0, 'y': 36.2, 'h': 2.8, 'order': -36, 'scale': 1, 'color': '#A07088'}))
# C04: lamps on the walkway and the bridges (the upper city is lit, not a dark attic)
for x, y, style, h in ((334.0, 37.4, 'capsules', 1.4), (356.4, 39.0, 'lamp_violet', 1.6), (363.0, 38.4, 'lamp_mushroom', 1.5), (325.6, 37.4, 'lamp_violet', 1.7)):
    Dec(t({'type': 'piece', 'style': A3 + style, 'x': x, 'y': y, 'h': h, 'order': -8, 'scale': 1, 'color': '#FFFFFF'}))
# the vascular bridges of C04 hang from the city's upper vault, and the shaft's climbing nodules from its walls
for x, top, bottom in ((349.6, 44.6, 38.2), (352.4, 44.6, 38.2), (355.6, 44.6, 39.0), (358.4, 44.6, 39.0), (361.6, 44.6, 38.4),
                       (364.4, 44.6, 38.4), (367.6, 44.6, 37.8), (371.8, 44.6, 37.8), (337.6, 44.6, F4), (346.2, 44.6, F4)):
    Dec(t({'type': 'cord', 'x': x, 'y': top, 'h': top - bottom + .25, 'w': .3, 'order': -7, 'speed': 1.0, 'color': '#C87890'}))
# lights: warm where people live, surgical blue on the lift, violet at the portico
for x, y, w, color, speed in ((313.0, 30.0, 6, '#F6A0B0', .45), (312.4, 23.4, 4, '#63D3D6', .5), (330.0, 33.4, 7, '#8361B6', .4),
                              (339.5, 29.0, 3.5, '#63D3D6', .6), (359.0, 31.6, 10, '#E8B98C', .35), (366.0, 31.4, 6, '#F6A0B0', .5),
                              (360.0, 40.6, 12, '#DB6D87', .4)):
    Dec(t({'type': 'light', 'x': x, 'y': y, 'w': w, 'scale': .8, 'color': color, 'speed': speed}))
for x, y, w, h, color in ((315, 31, 14, 7, '#FFC8D8'), (330, 33.5, 13, 4.5, '#E0B8FF'), (360, 32.5, 24, 6, '#FFE0C8'), (348, 41, 48, 5, '#FFB8C8')):
    Dec(t({'type': 'motes', 'x': x, 'y': y, 'w': w, 'h': h, 'count': 16, 'color': color, 'order': -3}))
for x, y, h in ((316.0, 35.4, 1.8), (334.0, 35.6, 1.4), (352.0, 36.8, 1.6)):
    Dec(t({'type': 'tendrils', 'x': x, 'y': y, 'h': h, 'order': -6}))
# every climbing membrane hangs from the vault on living cords: nothing floats without support
for x, top, bottom in ((330.8, 36.2, 33.3), (332.8, 36.2, 33.3), (327.8, 36.2, 35.3), (328.8, 36.2, 35.3),
                       (351.4, 38.0, 33.2), (353.2, 38.0, 33.2), (349.0, 38.0, 35.6), (350.4, 38.0, 35.6),
                       (320.0, 36.0, 29.2), (322.2, 36.0, 29.2)):
    Dec(t({'type': 'cord', 'x': x, 'y': top, 'h': top - bottom + .25, 'w': .3, 'order': -7, 'speed': 1.0, 'color': '#C87890'}))

open(path, 'w', encoding='utf-8', newline='\n').write(json.dumps(d, indent=1, ensure_ascii=False))
print('act3 zone A authored:', len(rooms), 'rooms')
