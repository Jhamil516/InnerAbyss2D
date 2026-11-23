"""Acto III — Ciudad de Carne: cut the first set of city pieces and inhabitants out of the reference sheets in
09_docs/acto_3 (references only: composition, materials, volume). Each crop is upscaled, matted with rembg (IS-Net)
through the enemy cut tool, trimmed, padded and written to Resources; normal maps are generated afterwards with
character-rig/tools/make_normals.py. The far city panorama is not matted: its edges are feathered instead.
usage: <venv python> cut_act3.py <scratch dir>"""
import glob, os, subprocess, sys
import numpy as np
from PIL import Image, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..', '..'))
DOCS = os.path.join(ROOT, '09_docs', 'acto_3')
RES = os.path.join(ROOT, 'Assets', '_InnerAbyss2D', 'Resources')
CUT = os.path.join(ROOT, '.claude', 'skills', 'enemy-boss-animation', 'tools', 'cut_creature.py')
scratch = os.path.abspath(sys.argv[1])
os.makedirs(scratch, exist_ok=True)


def sheet(key):
    return Image.open([g for g in glob.glob(os.path.join(DOCS, '*.png')) if key in os.path.basename(g)][0]).convert('RGB')


# (sheet key, box in the original sheet, output path under Resources, upscale)
PIECES = [
    ('Carne-5', (708, 816, 854, 920), 'Npcs/Village/act3/gate_cave', 3),
    ('Carne-5', (855, 852, 915, 896), 'Npcs/Village/act3/arch_small', 4),
    ('Carne-5', (712, 924, 791, 990), 'Npcs/Village/act3/lamp_mushroom', 4),
    ('Carne-5', (795, 924, 873, 990), 'Npcs/Village/act3/capsules', 4),
    ('Carne-5', (1079, 882, 1168, 988), 'Npcs/Village/act3/lamp_violet', 4),
    ('Carne-5', (1169, 906, 1218, 990), 'Npcs/Village/act3/capsule_tall', 4),
    ('Carne-5', (1024, 822, 1153, 888), 'Npcs/Village/act3/ledge_drip', 3),
    ('Carne-5', (919, 919, 1070, 990), 'Npcs/Village/act3/bridge_flesh', 3),
    ('Conceptual', (1350, 910, 1428, 1002), 'Npcs/Village/act3/window_lab', 4),
    ('Conceptual', (1436, 882, 1527, 940), 'Npcs/Village/act3/crystal_cluster', 4),
    ('Conceptual', (1273, 915, 1357, 1000), 'Npcs/Village/act3/pillar_ledge', 4),
    # inhabitants (NPC «art» folders): a worker cell and a portico guard
    ('Carne-2', (22, 752, 98, 828), 'Npcs/Citizen/concept', 5),
    ('Carne-2', (484, 735, 556, 830), 'Npcs/CityGuard/concept', 5),
    # increment 2 — Distritos Orgánicos: the clinic healer and the region's enemies (E31–E33)
    ('Carne-2', (294, 740, 376, 832), 'Npcs/Healer/concept', 5),
    ('Tablero de dise', (12, 762, 100, 816), 'Enemies/act3/urban_fragment', 5),
    ('ARTISTICO', (178, 748, 296, 866), 'Enemies/act3/patroller', 4),
    ('Tablero de dise', (108, 744, 212, 824), 'Enemies/act3/blade', 5),
    # increment 4 — the Guardián del Umbral (whole figure; split into body and blade-wings by split_guardian.py)
    ('ARTISTICO', (988, 722, 1356, 918), 'Enemies/act3/guardian_full', 4),
    # polish — E34 Nexo Infeccioso (a rooted stalk crowned by a vesicle) and E35 Autómata de Contención (armoured warden)
    ('BESTIARIO', (100, 842, 177, 940), 'Enemies/act3/nexus', 5),
    ('BESTIARIO', (336, 696, 419, 794), 'Enemies/act3/automaton', 5),
]

only = set(sys.argv[2:])
for key, box, out, up in PIECES:
    if only and os.path.basename(out) not in only and out not in only: continue
    im = sheet(key).crop(box)
    im = im.resize((im.width * up, im.height * up), Image.LANCZOS)
    name = out.replace('/', '_')
    tmp_in = os.path.join(scratch, name + '_crop.png')
    tmp_out = os.path.join(scratch, name + '_cut.png')
    im.save(tmp_in)
    subprocess.check_call([sys.executable, '-I', CUT, tmp_in, tmp_out, 'isnet-general-use'])
    cut = Image.open(tmp_out).convert('RGBA')
    bbox = cut.getchannel('A').point(lambda v: 255 if v > 12 else 0).getbbox()
    if bbox: cut = cut.crop(bbox)
    pad = Image.new('RGBA', (cut.width + 8, cut.height + 8), (0, 0, 0, 0))
    pad.alpha_composite(cut, (4, 4))
    dst = os.path.join(RES, out + '.png')
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    pad.save(dst)
    print('cut', out, pad.size)

if not only:
    # far city panorama: bridges, spires and domes (feathered rectangle, never matted)
    pano = sheet('ARTISTICO').crop((470, 0, 1100, 150))
    pano = pano.resize((pano.width * 2, pano.height * 2), Image.LANCZOS).convert('RGBA')
    w, h = pano.size
    yy, xx = np.mgrid[0:h, 0:w]
    fx = np.clip(np.minimum(xx, w - 1 - xx) / (w * .12), 0, 1)
    fy = np.clip(np.minimum(yy, h - 1 - yy) / (h * .22), 0, 1)
    alpha = (np.minimum(fx, fy) ** 1.2 * 255).astype(np.uint8)
    pano.putalpha(Image.fromarray(alpha).filter(ImageFilter.GaussianBlur(3)))
    pano.save(os.path.join(RES, 'Npcs/Village/act3/far_city.png'))
    print('panorama', pano.size)
