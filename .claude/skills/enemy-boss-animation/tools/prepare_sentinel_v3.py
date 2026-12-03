"""Crimson Sentinel redesign (09_docs/Boss_Act1_Redesign, 2026-12-03): one individual, two states.
Builds Resources/Enemies/v3 from the two aligned concept views (phase I closed / phase II opened):
  sentinel_p1.png, sentinel_p2.png  — same canvas, same crop, mirrored to face right (the code's convention)
  sentinel_cracks.png               — glowing fissures that branch out of the chest core, inside the body only
  sentinel_shards.png               — chest-plate fragments cut from phase I (irregular shards, real alpha)
  sentinel_meta.json                — core position (uv), canvas size and each shard's atlas rect + source uv
Normal maps are generated afterwards with character-rig/tools/make_normals.py (p1, p2).
usage: python prepare_sentinel_v3.py [project root]"""
import json, math, os, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = sys.argv[1] if len(sys.argv) > 1 else 'A:/Unity_Projects/InnerAbyss2D'
SRC = ROOT + '/09_docs/Boss_Act1_Redesign'
OUT = ROOT + '/Assets/_InnerAbyss2D/Resources/Enemies/v3'
os.makedirs(OUT, exist_ok=True)
PAD = 12

p1 = Image.open(SRC + '/Centinela_Fase1_Concepto.png').convert('RGBA').transpose(Image.FLIP_LEFT_RIGHT)
p2 = Image.open(SRC + '/Centinela_Fase2_Concepto.png').convert('RGBA').transpose(Image.FLIP_LEFT_RIGHT)
assert p1.size == p2.size
a1 = np.asarray(p1)[..., 3]
a2 = np.asarray(p2)[..., 3]
union = np.maximum(a1, a2)
ys, xs = np.where(union > 8)
x0, x1 = max(0, xs.min() - PAD), min(p1.width, xs.max() + PAD + 1)
y0, y1 = max(0, ys.min() - PAD), min(p1.height, ys.max() + PAD + 1)
box = (int(x0), int(y0), int(x1), int(y1))
p1, p2 = p1.crop(box), p2.crop(box)
W, H = p1.size


def clean(img):
    """straight alpha: drop near-invisible fringe so the concept's matte never shows as a halo"""
    arr = np.asarray(img).copy()
    a = arr[..., 3].astype(np.float32)
    a[a < 10] = 0
    arr[..., 3] = a.astype(np.uint8)
    arr[a == 0, :3] = 0
    return Image.fromarray(arr, 'RGBA')


p1, p2 = clean(p1), clean(p2)
p1.save(OUT + '/sentinel_p1.png')
p2.save(OUT + '/sentinel_p2.png')

# ---- the core: the cyan heart of phase II (centroid of saturated cyan pixels)
c2 = np.asarray(p2).astype(np.float32)
r, g, b, a = c2[..., 0], c2[..., 1], c2[..., 2], c2[..., 3]
cyan = (g > 150) & (b > 150) & (r < 140) & (a > 128)
cy, cx = np.where(cyan)
# the biggest cyan cluster sits in the chest: weight by density around each pixel
core_x, core_y = float(np.median(cx)), float(np.median(cy))
near = (np.abs(cx - core_x) < 160) & (np.abs(cy - core_y) < 160)
core_x, core_y = float(cx[near].mean()), float(cy[near].mean())
core_u, core_v = core_x / W, 1.0 - core_y / H      # v from the bottom (Unity)
print('canvas', W, H, 'core px', round(core_x), round(core_y), 'uv', round(core_u, 3), round(core_v, 3))

# ---- fissures: branching cracks from the core, clipped to the body (both phases), cyan near the core, crimson outward
rng = random.Random(7)
body = Image.fromarray(((np.minimum(a1[box[1]:box[3], box[0]:box[2]], 255) > 90) & (a2[box[1]:box[3], box[0]:box[2]] > 90)).astype(np.uint8) * 255)
cracks = Image.new('RGBA', (W, H), (0, 0, 0, 0))
draw = ImageDraw.Draw(cracks)
maxr = math.hypot(W, H) * .27     # the torso and shoulders: the plates crack, not the membranes


def colour(dist):
    t = min(1.0, dist / (maxr * .55))
    cy_ = (83, 215, 212)       # #53D7D4 core cyan
    cr_ = (219, 52, 81)        # #DB3451 crimson edge
    return tuple(int(cy_[i] * (1 - t) + cr_[i] * t) for i in range(3))


def branch(x, y, ang, length, width, depth):
    steps = int(length / 9)
    for _ in range(steps):
        ang += rng.uniform(-.38, .38)
        nx, ny = x + math.cos(ang) * 9, y + math.sin(ang) * 9
        if not (0 <= nx < W and 0 <= ny < H):
            return
        d = math.hypot(nx - core_x, ny - core_y)
        draw.line([(x, y), (nx, ny)], fill=colour(d) + (235,), width=max(1, int(round(width))))
        x, y = nx, ny
        width *= .985
        if depth < 3 and rng.random() < .07:
            branch(x, y, ang + rng.choice((-1, 1)) * rng.uniform(.5, 1.0), length * .45, width * .7, depth + 1)


for i in range(11):
    ang = i / 11 * math.tau + rng.uniform(-.15, .15)
    # thick enough to read at game scale (~1/3 of this canvas on screen)
    branch(core_x + math.cos(ang) * 18, core_y + math.sin(ang) * 18, ang, rng.uniform(.5, 1.0) * maxr, rng.uniform(8.0, 11.0), 0)
# a soft glow under the lines, then clip to the body
glow = cracks.filter(ImageFilter.GaussianBlur(9))
ga = np.asarray(glow).astype(np.float32)
ga[..., 3] *= .55
merged = Image.alpha_composite(Image.fromarray(ga.astype(np.uint8), 'RGBA'), cracks)
m = np.asarray(merged).copy()
m[..., 3] = (m[..., 3].astype(np.float32) * (np.asarray(body).astype(np.float32) / 255.0)).astype(np.uint8)
Image.fromarray(m, 'RGBA').save(OUT + '/sentinel_cracks.png')

# ---- shards: the chest plates of phase I that break away when the shell opens
shards, tiles = [], []
for i in range(8):
    ang = i / 8 * math.tau + rng.uniform(-.2, .2)
    dist = rng.uniform(55, 120)
    sx, sy = core_x + math.cos(ang) * dist, core_y + math.sin(ang) * dist
    rad = rng.uniform(34, 52)
    pts = [(sx + math.cos(t) * rad * rng.uniform(.55, 1.0), sy + math.sin(t) * rad * rng.uniform(.55, 1.0))
           for t in sorted(rng.uniform(0, math.tau) for _ in range(rng.randint(5, 7)))]
    bx0, by0 = int(min(p[0] for p in pts)) - 2, int(min(p[1] for p in pts)) - 2
    bx1, by1 = int(max(p[0] for p in pts)) + 3, int(max(p[1] for p in pts)) + 3
    mask = Image.new('L', (W, H), 0)
    ImageDraw.Draw(mask).polygon(pts, fill=255)
    piece = p1.copy()
    pa = np.asarray(piece).copy()
    pa[..., 3] = (pa[..., 3].astype(np.float32) * np.asarray(mask).astype(np.float32) / 255.0).astype(np.uint8)
    tile = Image.fromarray(pa, 'RGBA').crop((bx0, by0, bx1, by1))
    if np.asarray(tile)[..., 3].max() < 40:
        continue
    tiles.append(tile)
    shards.append({'u': (sx / W), 'v': 1.0 - sy / H})
atlas_w = sum(t.width for t in tiles) + 4 * len(tiles)
atlas_h = max(t.height for t in tiles)
atlas = Image.new('RGBA', (atlas_w, atlas_h), (0, 0, 0, 0))
x = 0
for t, s in zip(tiles, shards):
    atlas.paste(t, (x, 0), t)
    s.update({'x': x, 'y': atlas_h - t.height, 'w': t.width, 'h': t.height})   # rect from the bottom-left (Unity)
    x += t.width + 4
atlas.save(OUT + '/sentinel_shards.png')

json.dump({'width': W, 'height': H, 'coreU': round(core_u, 4), 'coreV': round(core_v, 4), 'shards': shards},
          open(OUT + '/sentinel_meta.json', 'w'), indent=1)
print('shards', len(shards), 'atlas', atlas.size)
