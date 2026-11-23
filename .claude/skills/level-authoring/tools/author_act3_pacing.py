"""Acto III — Ciudad de Carne, pacing pass (polish 2026-11-23). Run after author_act3_zone_e.py.
Idempotent: elements tagged "_src": "act3p" are removed before re-adding.
The review of the 25 rooms (InnerAbyssAct3PolishTests.Act3_Review_EveryRoom) counted 14 enemies in the whole city and long
stretches without any threat. This pass adds the two families the script still lacked and a few regular enemies, away from
sanctuaries, checkpoints, the plaza hub, the Guardian's arena and the district after the disaster (no repetitive enemies there):
  E34 Nexo Infeccioso   (kind spore, variant "nexus", profile a3_nexus): rooted over a passage — a long tell, a burst of three
                        spores and a contagious pool; a pulse up close; a hit during the tell or the burst breaks it.
  E35 Autómata de Contención (kind immune, variant "warden", profile a3_automaton): heavy and slow to turn, strong from the
                        front; alternates the shield bash with a stomp whose floor wave must be jumped; flank it.
usage: python author_act3_pacing.py <path to SC_Act1_Prototype.json>"""
import json, sys

path = sys.argv[1]
d = json.loads(open(path, encoding='utf-8').read())
TAG = 'act3p'
d['enemies'] = [x for x in d['enemies'] if x.get('_src') != TAG]
N = lambda e: d['enemies'].append(dict(e, _src=TAG))

# E34 · Nexo Infeccioso — over the walkway, the housing pods, the division tower and the withered gardens (never on a
# puzzle: a burst would cut a power being cast; never at a platform edge: it is rooted but still a body)
for x, y in ((370.0, 37.8), (399.0, 47.8), (429.0, 49.8), (589.0, 43.8)):
    N({'kind': 'spore', 'profile': 'a3_nexus', 'variant': 'nexus', 'x': x, 'y': y, 'health': 6, 'zone': 1.0})
# E35 · Autómata de Contención — the Pulse Canal (beside the shielded patroller: a duo to flank) and the east end of the
# archive; never on a puzzle floor (the C12 descent, the anchor of C17) nor beside a checkpoint
for x, y in ((346.0, 15.6), (450.0, 39.8)):
    N({'kind': 'immune', 'profile': 'a3_automaton', 'variant': 'warden', 'x': x, 'y': y, 'health': 12, 'zone': 2.0})
# regular enemies where the review found long quiet stretches
N({'kind': 'parasite', 'x': 392.0, 'y': 44.0, 'zone': 2.5, 'health': 3})                                        # C09 between the pods
N({'kind': 'fragment', 'profile': 'a3_blade', 'variant': 'agile', 'x': 427.0, 'y': 39.8, 'health': 5, 'zone': 2.0})  # C15 tower floor

open(path, 'w', encoding='utf-8', newline='\n').write(json.dumps(d, indent=1, ensure_ascii=False))
print('act3 pacing:', sum(1 for e in d['enemies'] if e.get('_src') == TAG), 'enemies')
