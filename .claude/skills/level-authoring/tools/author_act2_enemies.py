"""Acto II — regional bestiary (guion §6). Run after zones A → B → C → D.
Idempotent: elements tagged "_src": "act2e" are removed before re-adding; Act II enemies placed by the zone
scripts get their regional look (profile) and behaviour variant in place (re-running the zone scripts resets
them and this script applies them again).
Art cut from 09_docs/Acto_2/ACTO2_Referencia_Bestiario.png into Resources/Enemies/act2 (profiles a2_* in
Resources/Enemies/enemy_profiles.json, each reusing an Act I behaviour and its clip set):
  Esporita Errante  = a2_sporeling (parasite AI)      · Cazador de Corrientes = a2_volatile (parasite AI, variant hunter)
  Guardián Alveolar = a2_guardian  (immune AI, leaf shield) · Entidad de Esporas = a2_burst (spore AI, rooted)
  Rastreador Fúngico = a2_tracker (macrophage AI)     · Hongo Veloz = a2_mushroom (fragment AI, regional fragment)
  Raíz Enferma = entry "diseased_root" (hazard; Kael's Corte purificador disables it for good)
usage: python author_act2_enemies.py <path to SC_Act1_Prototype.json>"""
import json, sys

path = sys.argv[1]
d = json.loads(open(path, encoding='utf-8').read())
TAG = 'act2e'
A, F, LOW = -3.15, 27.2, 18.6     # zone A floor, zone C/D floor, C05 floor


def strip(lst):
    return [x for x in (lst or []) if not (isinstance(x, dict) and x.get('_src') == TAG)]


def t(x):
    x['_src'] = TAG
    return x


d['enemies'] = strip(d.get('enemies'))
d['entries'] = strip(d.get('entries'))

# ------------------------------------------------------------------ regional look for the enemies already placed
# (x, kind) -> changes. The zone A fragment keeps the Act I look on purpose: the visual link with the Mar Carmesí.
looks = {
    (130.2, 'parasite'): {'profile': 'a2_sporeling'},
    (139.2, 'parasite'): {'profile': 'a2_sporeling'},
    (154.0, 'fragment'): {'profile': 'a2_mushroom'},
    (170.4, 'parasite'): {'profile': 'a2_volatile', 'variant': 'hunter', 'health': 4},
    (187.4, 'fragment'): {'profile': 'a2_mushroom'},
    (211.0, 'parasite'): {'profile': 'a2_volatile', 'variant': 'hunter', 'health': 4},
    (193.0, 'fragment'): {'kind': 'macrophage', 'profile': 'a2_tracker', 'health': 6},
    (251.0, 'parasite'): {'profile': 'a2_sporeling'},
    (241.6, 'fragment'): {'profile': 'a2_mushroom'},
}
applied = 0
for e in d['enemies']:
    if not str(e.get('_src', '')).startswith('act2'):
        continue
    key = (round(e['x'], 1), e['kind'])
    if key in looks:
        e.update(looks[key]); applied += 1
        looks.pop(key)
    elif e.get('kind') == 'macrophage' and e.get('profile') == 'a2_tracker':
        applied += 1      # already converted by a previous run (kind changed)
assert not looks or all(k[1] == 'fragment' for k in looks), looks

# ------------------------------------------------------------------ new regional enemies
E = d['enemies'].append
E(t({'kind': 'immune', 'profile': 'a2_guardian', 'x': 120.6, 'y': A, 'health': 6, 'zone': 2.2}))          # A02 garden: guards the canopy climb
E(t({'kind': 'parasite', 'profile': 'a2_volatile', 'variant': 'hunter', 'x': 162.6, 'y': 21.4, 'health': 4, 'zone': 2.4}))  # B04 mirador: current hunter
E(t({'kind': 'spore', 'profile': 'a2_burst', 'x': 184.6, 'y': F, 'health': 4, 'zone': 1.0}))              # C01 withered spore entity
E(t({'kind': 'immune', 'profile': 'a2_guardian', 'x': 190.4, 'y': F, 'health': 7, 'zone': 2.0, 'variant': 'armored'}))   # C01 membrane guardian
E(t({'kind': 'parasite', 'profile': 'a2_sporeling', 'x': 236.0, 'y': 31.0, 'health': 2, 'zone': 2.0, 'requiresFlag': 'act2.boss.spore_mother'}))  # D01 after the boss: life returns

# ------------------------------------------------------------------ Raíces Enfermas (hazard; the cut disables them)
R = d['entries'].append
R(t({'type': 'diseased_root', 'id': 'act2.root.withered_edge', 'x': 188.4, 'y': F, 'amount': 1}))
R(t({'type': 'diseased_root', 'id': 'act2.root.intervention', 'x': 209.8, 'y': F, 'amount': -1}))    # teaches the purifying cut
R(t({'type': 'diseased_root', 'id': 'act2.root.silent', 'x': 189.2, 'y': LOW, 'amount': 1}))
R(t({'type': 'diseased_root', 'id': 'act2.root.pollen', 'x': 255.0, 'y': F, 'amount': -1}))

open(path, 'w', encoding='utf-8', newline='\n').write(json.dumps(d, indent=1, ensure_ascii=False))
print('act2 bestiary: looks applied', applied, '- new enemies 5 - roots 4')
