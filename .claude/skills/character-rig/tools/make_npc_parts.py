"""Paint the Aldea del Flujo cell-homes (and, with --npcs, the obsolete procedural inhabitants Luma, Daren,
Sira, Orven -- replaced by the illustrated sheets cut into Resources/Npcs/<Name>/concept.png) as separate PNGs with baked volume (soft lambert from a rounded height field, membrane rim,
subsurface core glow, cellular texture, specular), so NpcBody2D / VillageHome2D can articulate them
and URP 2D lights shade them through the *_n.png maps (run make_normals.py afterwards).

TRANSITION ART: procedural painting that keeps each character's silhouette and palette readable
until the illustrated designs listed as pending in GDD v4.0 exist. Not final illustration.

Usage (project root): python -I .claude/skills/character-rig/tools/make_npc_parts.py [--out Assets/_InnerAbyss2D/Resources/Npcs]
"""
import argparse
import math
import os

import numpy as np
from PIL import Image
from scipy import ndimage

RNG = np.random.default_rng(1729)
LIGHT = np.array([-.42, .55, .72])
LIGHT = LIGHT / np.linalg.norm(LIGHT)


# ---------------------------------------------------------------- shapes
def grid(w, h):
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    return x + .5, h - (y + .5)   # y up


def blob(w, h, cx, cy, rx, ry, harm=(), aa=1.5, squash_top=0.0):
    """Organic closed shape: ellipse with angular harmonics. Returns coverage 0..1."""
    x, y = grid(w, h)
    dx, dy = (x - cx) / rx, (y - cy) / ry
    if squash_top:
        dy = np.where(dy > 0, dy * (1 + squash_top), dy)
    th = np.arctan2(dy, dx)
    k = np.ones_like(th)
    for n, amp, ph in harm:
        k = k + amp * np.cos(n * th + ph)
    r = np.sqrt(dx * dx + dy * dy) / k
    px = aa / max(rx, ry)
    return np.clip((1 - r) / px * .5 + .5, 0, 1)


def capsule(w, h, x0, y0, x1, y1, r0, r1, aa=1.5):
    x, y = grid(w, h)
    ax, ay = x1 - x0, y1 - y0
    L2 = ax * ax + ay * ay
    t = np.clip(((x - x0) * ax + (y - y0) * ay) / L2, 0, 1)
    px, py = x0 + ax * t, y0 + ay * t
    d = np.hypot(x - px, y - py) - (r0 + (r1 - r0) * t)
    return np.clip(-d / aa * .5 + .5, 0, 1)


def curve_tube(w, h, pts, r0, r1, aa=1.5):
    m = np.zeros((h, w), np.float32)
    n = len(pts) - 1
    for i in range(n):
        a, b = pts[i], pts[i + 1]
        m = np.maximum(m, capsule(w, h, a[0], a[1], b[0], b[1], r0 + (r1 - r0) * i / n, r0 + (r1 - r0) * (i + 1) / n, aa))
    return m


# ---------------------------------------------------------------- painting
def shade(mask, base, core=None, rim=None, spec=.55, tex=.08, translucency=0.0, outline=.38, light_k=.42, cells=40, seed=0):
    """Paint a part: returns RGBA float array."""
    rng = np.random.default_rng(seed)
    h, w = mask.shape
    inside = mask > .5
    dist = ndimage.distance_transform_edt(inside).astype(np.float32)
    R = max(1.0, dist.max())
    t = np.clip(dist / R, 0, 1)
    height = np.sqrt(1 - (1 - t) ** 2)
    hb = ndimage.gaussian_filter(height, max(1.2, R * .05))   # smooth large parts (no faceting)
    gy, gx = np.gradient(hb)
    nx, ny = -gx * R * .9, gy * R * .9          # image rows go down: flip y
    nz = np.ones_like(nx)
    nl = np.sqrt(nx * nx + ny * ny + nz * nz)
    lam = np.clip((nx * LIGHT[0] + ny * LIGHT[1] + nz * LIGHT[2]) / nl, 0, 1)
    base = np.array(base, np.float32)
    col = base[None, None, :] * (1 - light_k + light_k * 1.35 * lam[..., None])
    # cellular texture: soft spots, a few darker pores
    spots = np.zeros((h, w), np.float32)
    for _ in range(cells):
        cx, cy = rng.uniform(0, w), rng.uniform(0, h)
        rr = rng.uniform(.02, .07) * min(w, h)
        x, y = grid(w, h)
        spots += np.exp(-((x - cx) ** 2 + (y - cy) ** 2) / (2 * rr * rr)) * rng.choice([-1, 1], p=[.35, .65])
    spots = ndimage.gaussian_filter(spots, 1.0)
    col = col * (1 + tex * np.clip(spots, -1.5, 1.5)[..., None])
    if core is not None:
        g = (t ** 1.6)[..., None]
        col = col * (1 - .45 * g) + np.array(core, np.float32)[None, None, :] * .45 * g * 1.25
    if rim is not None:
        band = np.clip(1 - np.abs(t - .14) / .07, 0, 1)[..., None]
        col = col + np.array(rim, np.float32)[None, None, :] * band * .55
    # specular glint upper-left
    x, y = grid(w, h)
    ys, xs = np.nonzero(inside)
    if len(xs):
        cx = xs.min() + (xs.max() - xs.min()) * .33
        cy = h - (ys.min() + (ys.max() - ys.min()) * .28)
        sr = (xs.max() - xs.min()) * .12
        g = np.exp(-((x - cx) ** 2 + (y - cy) ** 2) / (2 * sr * sr)) * spec * (t > .2)
        col = col + g[..., None] * .8
    # dark membrane outline for readability
    edge = np.clip(1 - t / .06, 0, 1)[..., None]
    col = col * (1 - outline * edge)
    a = mask.copy()
    if translucency:
        a = a * (1 - translucency * np.clip(t * 1.4, 0, 1) ** 1.5)
    return np.dstack([np.clip(col, 0, 1), np.clip(a, 0, 1)])


def over(dst, src):
    a = src[..., 3:4]
    out = dst.copy()
    out[..., :3] = src[..., :3] * a + dst[..., :3] * (1 - a)
    out[..., 3:4] = a + dst[..., 3:4] * (1 - a)
    return out


def paint_spots(img, mask_fn, color, alpha=1.0):
    m = mask_fn
    layer = np.dstack([np.broadcast_to(np.array(color, np.float32), m.shape + (3,)), m * alpha])
    return over(img, layer)


def glow(w, h, cx, cy, r, color, k=1.0):
    x, y = grid(w, h)
    d2 = ((x - cx) ** 2 + (y - cy) ** 2) / (2 * r * r)
    g = np.exp(-d2) * k * np.clip(1 - d2 / 4.5, 0, 1)   # windowed: no faint square at the canvas edge
    return np.dstack([np.broadcast_to(np.array(color, np.float32), g.shape + (3,)), np.clip(g, 0, 1)])


def save(img, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    arr = (np.clip(img, 0, 1) * 255).astype(np.uint8)
    Image.fromarray(arr, "RGBA").save(path, optimize=True)
    print("wrote", path)


# ---------------------------------------------------------------- shared parts
def eye_parts(out, name, sclera=(.97, .93, .86), iris=(.25, .8, .7), size=96, narrow=1.0):
    w = h = size
    s = blob(w, h, w / 2, h / 2, w * .44, h * .44 * narrow)
    save(shade(s, sclera, spec=.7, tex=.02, outline=.55, light_k=.25, cells=4), f"{out}/{name}_eye.png")
    p = blob(w, h, w / 2, h / 2, w * .26, h * .26 * max(.7, narrow))
    pupil = shade(p, iris, core=(.04, .05, .08), spec=0, tex=.03, outline=.6, light_k=.2, cells=4)
    pupil = over(pupil, glow(w, h, w * .4, h * .6, w * .06, (1, 1, 1), 1.0))
    save(pupil, f"{out}/{name}_pupil.png")


# ---------------------------------------------------------------- Luma: small, round, curious (coral)
def luma(out):
    w, h = 420, 400
    body = blob(w, h, 210, 185, 175, 165, harm=[(3, .03, .4), (5, .02, 1.1)], squash_top=-.05)
    img = shade(body, (.98, .55, .58), core=(1, .82, .74), rim=(1, .75, .8), spec=.6, seed=1)
    belly = blob(w, h, 215, 140, 110, 85)
    img = over(img, np.dstack([np.broadcast_to(np.array((1, .86, .8), np.float32), belly.shape + (3,)), belly * body * .55]))
    # freckle pores
    for i, (fx, fy) in enumerate([(120, 250), (300, 255), (150, 280), (270, 290)]):
        img = over(img, np.dstack([np.broadcast_to(np.array((.85, .35, .45), np.float32), body.shape + (3,)), blob(w, h, fx, fy, 9, 8) * .6]))
    save(img, f"{out}/Luma/body.png")
    # antenna stalk (pivot at bottom) + glowing bulb
    sw, sh = 90, 260
    stalk = curve_tube(sw, sh, [(45, 8), (52, 80), (40, 160), (48, 235)], 10, 6)
    save(shade(stalk, (.95, .5, .6), rim=(1, .8, .85), spec=.3, cells=6, seed=2), f"{out}/Luma/antenna.png")
    bw = 120
    bulb = blob(bw, bw, 60, 60, 44, 44)
    b = shade(bulb, (1, .9, .6), core=(1, 1, .85), spec=.8, tex=.02, outline=.2, light_k=.2, cells=3, seed=3)
    save(over(glow(bw, bw, 60, 60, 30, (1, .95, .7), .5), b), f"{out}/Luma/bulb.png")
    fw, fh = 140, 100
    foot = blob(fw, fh, 70, 45, 58, 38, harm=[(2, .05, 0)])
    save(shade(foot, (.88, .42, .5), spec=.3, seed=4, cells=8), f"{out}/Luma/foot.png")
    eye_parts(f"{out}/Luma", "luma", iris=(.35, .85, .75), size=110)


# ---------------------------------------------------------------- Daren: tall guardian (teal + amber chitin)
def daren(out):
    w, h = 360, 620
    body = capsule(w, h, 180, 120, 180, 470, 120, 105)
    body = np.maximum(body, blob(w, h, 180, 520, 92, 80))
    img = shade(body, (.32, .62, .66), core=(.55, .85, .8), rim=(.6, .95, .9), spec=.45, seed=11)
    # ventral stripes
    for i in range(4):
        yy = 170 + i * 55
        stripe = blob(w, h, 190, yy, 70 - i * 6, 10)
        img = over(img, np.dstack([np.broadcast_to(np.array((.2, .45, .5), np.float32), body.shape + (3,)), stripe * body * .5]))
    save(img, f"{out}/Daren/body.png")
    pw, ph = 300, 220
    plate = blob(pw, ph, 150, 100, 135, 80, harm=[(2, .08, 0), (3, .05, .7)], squash_top=.15)
    p = shade(plate, (.86, .55, .26), core=(1, .78, .45), rim=(1, .85, .55), spec=.75, tex=.12, outline=.5, light_k=.55, seed=12)
    for i in range(3):
        groove = blob(pw, ph, 150, 70 + i * 32, 110 - i * 18, 4)
        p = over(p, np.dstack([np.broadcast_to(np.array((.45, .25, .1), np.float32), plate.shape + (3,)), groove * plate * .55]))
    save(p, f"{out}/Daren/pauldron.png")
    cw, ch = 220, 200
    crest = np.maximum(blob(cw, ch, 110, 70, 80, 50, squash_top=.6), capsule(cw, ch, 110, 70, 125, 185, 26, 6))
    save(shade(crest, (.9, .6, .28), core=(1, .82, .5), spec=.7, tex=.1, outline=.5, seed=13), f"{out}/Daren/crest.png")
    # spear: shaft + membrane blade (pivot at grip)
    spw, sph = 120, 760
    shaft = capsule(spw, sph, 60, 10, 60, 560, 9, 8)
    sp = shade(shaft, (.55, .38, .26), spec=.3, tex=.1, cells=10, seed=14)
    blade = blob(spw, sph, 60, 640, 40, 115, harm=[(1, .12, -math.pi / 2)])
    bl = shade(blade, (.65, 1, .9), core=(.9, 1, .95), spec=.8, tex=.03, translucency=.45, outline=.35, seed=15)
    save(over(sp, bl), f"{out}/Daren/spear.png")
    lw, lh = 140, 220
    leg = capsule(lw, lh, 70, 30, 70, 200, 42, 50)
    leg = np.maximum(leg, blob(lw, lh, 70, 30, 62, 28))
    save(shade(leg, (.26, .5, .55), spec=.25, seed=16, cells=10), f"{out}/Daren/leg.png")
    eye_parts(f"{out}/Daren", "daren", sclera=(1, .9, .62), iris=(.9, .45, .15), size=90, narrow=.55)


# ---------------------------------------------------------------- Sira: floating memory keeper (pale cyan jelly)
def sira(out):
    w, h = 460, 400
    bell = blob(w, h, 230, 170, 200, 175, harm=[(8, .025, 0)], squash_top=.0)
    x, y = grid(w, h)
    bell = bell * np.clip((y - 40) / 18, 0, 1)                       # flat scalloped bottom
    scallop = 0.5 + 0.5 * np.cos((x - 230) / 200 * math.pi * 4)
    bell = bell * np.clip((y - 40 - 14 * scallop) / 10 + 1, 0, 1)
    img = shade(bell, (.55, .86, .95), core=(.85, 1, 1), rim=(.8, 1, 1), spec=.85, tex=.05, translucency=.55, outline=.3, seed=21)
    # inner memory veins
    for i in range(7):
        a = -math.pi * .85 + i * math.pi * .7 / 6 + math.pi * .075
        pts = [(230 + math.cos(a) * r, 120 + math.sin(-a) * r * .2 + r * .6) for r in np.linspace(10, 150, 6)]
        vein = curve_tube(w, h, pts, 5, 2)
        img = over(img, np.dstack([np.broadcast_to(np.array((.75, 1, .95), np.float32), vein.shape + (3,)), vein * bell * .45]))
    save(img, f"{out}/Sira/bell.png")
    cw = 200
    core = blob(cw, cw, 100, 100, 70, 70, harm=[(5, .05, 0)])
    c = shade(core, (.75, 1, .85), core=(1, 1, .92), spec=.6, tex=.04, outline=.15, light_k=.2, seed=22)
    save(over(glow(cw, cw, 100, 100, 55, (.7, 1, .9), .6), c), f"{out}/Sira/core.png")
    tw, th = 40, 60
    seg = blob(tw, th, 20, 30, 14, 26)
    save(shade(seg, (.6, .9, .95), spec=.4, tex=.02, translucency=.35, outline=.25, cells=2, seed=23), f"{out}/Sira/filament.png")
    eye_parts(f"{out}/Sira", "sira", sclera=(.9, .98, 1), iris=(.45, .5, .95), size=120, narrow=.8)


# ---------------------------------------------------------------- Orven: wide slow elder (moss + ochre), root staff
def orven(out):
    w, h = 520, 440
    body = blob(w, h, 260, 190, 225, 180, harm=[(2, .06, math.pi / 2), (4, .03, .3)])
    img = shade(body, (.62, .55, .34), core=(.85, .74, .48), rim=(.9, .85, .6), spec=.35, tex=.14, seed=31, cells=70)
    # lichen patches
    for i in range(9):
        lx, ly = 130 + (i * 53) % 280, 120 + (i * 71) % 180
        patch = blob(w, h, lx, ly, 26 + i % 3 * 8, 18 + i % 2 * 6, harm=[(5, .15, i)])
        img = over(img, np.dstack([np.broadcast_to(np.array((.45, .62, .35), np.float32), body.shape + (3,)), patch * body * .55]))
    save(img, f"{out}/Orven/body.png")
    hw, hh = 600, 300
    hood = blob(hw, hh, 300, 150, 280, 120, harm=[(3, .04, .2), (7, .02, 0)], squash_top=-.2)
    x, y = grid(hw, hh)
    hood = hood * np.clip((y - 60 - 25 * np.abs(np.sin((x - 300) / 70))) / 12 + 1, 0, 1)
    hd = shade(hood, (.5, .38, .3), core=(.7, .55, .4), rim=(.85, .7, .5), spec=.4, tex=.15, outline=.45, seed=32, cells=60)
    for i in range(7):
        gill = capsule(hw, hh, 140 + i * 53, 75, 150 + i * 50, 120, 5, 3)
        hd = over(hd, np.dstack([np.broadcast_to(np.array((.3, .2, .16), np.float32), hood.shape + (3,)), gill * hood * .5]))
    save(hd, f"{out}/Orven/hood.png")
    bw, bh = 60, 200
    strand = curve_tube(bw, bh, [(30, 195), (34, 130), (26, 60), (30, 8)], 9, 4)
    save(shade(strand, (.8, .78, .62), spec=.2, tex=.05, cells=4, seed=33), f"{out}/Orven/beard.png")
    sw, sh = 200, 720
    staff = curve_tube(sw, sh, [(100, 10), (92, 200), (108, 400), (96, 560), (110, 640)], 14, 11)
    knot = blob(sw, sh, 100, 650, 60, 52, harm=[(4, .18, .5)])
    st = shade(np.maximum(staff, knot), (.45, .32, .2), core=(.6, .45, .3), spec=.3, tex=.18, seed=34, cells=30)
    st = over(st, glow(sw, sh, 100, 655, 26, (.75, 1, .7), .9))
    save(st, f"{out}/Orven/staff.png")
    eye_parts(f"{out}/Orven", "orven", sclera=(.95, .9, .7), iris=(.5, .7, .3), size=80, narrow=.6)


# ---------------------------------------------------------------- homes: cell dwellings with doorway & pores
def home(out, name, base, inner, seed, wide=1.0, tall=1.0, harm=()):
    w, h = int(640 * wide), int(520 * tall)
    cx = w / 2
    shell = blob(w, h, cx, h * .36, w * .46, h * .58, harm=harm, squash_top=.05)
    x, y = grid(w, h)
    shell = shell * np.clip((y - 6) / 6, 0, 1)
    img = shade(shell, base, core=inner, rim=tuple(min(1, c * 1.3) for c in base), spec=.4, tex=.12, translucency=.0, outline=.45, seed=seed, cells=80)
    # membrane ribs
    for i in range(5):
        a = (i - 2) * .32
        pts = [(cx + math.sin(a) * w * .45 * s, h * .02 + h * .9 * s ** .8) for s in np.linspace(0, 1, 7)]
        rib = curve_tube(w, h, pts, 7, 3)
        img = over(img, np.dstack([np.broadcast_to(np.array(tuple(c * .6 for c in base), np.float32), shell.shape + (3,)), rib * shell * .45]))
    # doorway: dark arched opening with warm inner glow
    door = blob(w, h, cx, h * .17, w * .12, h * .2, squash_top=.25) * np.clip((y - 6) / 4, 0, 1)
    img = over(img, np.dstack([np.broadcast_to(np.array((.12, .03, .05), np.float32), door.shape + (3,)), door * .96]))
    warm = glow(w, h, cx, h * .12, w * .08, (1, .7, .4), .85)
    warm[..., 3] *= door
    img = over(img, warm)
    door_rim = np.clip(blob(w, h, cx, h * .17, w * .14, h * .225, squash_top=.25) - door, 0, 1) * shell
    img = over(img, np.dstack([np.broadcast_to(np.array(tuple(min(1, c * 1.35) for c in base), np.float32), door.shape + (3,)), door_rim * .8]))
    save(img, f"{out}/Homes/{name}.png")


def home_parts(out):
    w = 120
    pore = blob(w, w, 60, 60, 40, 46)
    p = np.dstack([np.broadcast_to(np.array((.15, .04, .06), np.float32), pore.shape + (3,)), pore])
    p = over(p, glow(w, w, 60, 56, 26, (1, .78, .45), .95))
    rimm = np.clip(blob(w, w, 60, 60, 50, 56) - pore, 0, 1)
    p = over(p, np.dstack([np.broadcast_to(np.array((.95, .6, .55), np.float32), pore.shape + (3,)), rimm * .8]))
    save(p, f"{out}/Homes/pore.png")
    rw, rh = 260, 140
    roots = np.zeros((rh, rw), np.float32)
    for i, (x0, x1) in enumerate([(130, 20), (130, 70), (130, 190), (130, 245), (130, 130)]):
        roots = np.maximum(roots, curve_tube(rw, rh, [(x0, 135), ((x0 + x1) / 2 + (i - 2) * 6, 70), (x1, 6)], 13, 4))
    save(shade(roots, (.55, .2, .25), spec=.25, tex=.12, seed=41, cells=12), f"{out}/Homes/roots.png")
    vw, vh = 120, 220
    vent = capsule(vw, vh, 60, 10, 62, 180, 34, 22)
    vent = np.maximum(vent, blob(vw, vh, 62, 185, 32, 22))
    v = shade(vent, (.7, .35, .42), core=(.95, .6, .6), spec=.35, seed=42, cells=10)
    mouth = blob(vw, vh, 62, 192, 18, 9)
    v = over(v, np.dstack([np.broadcast_to(np.array((.2, .05, .07), np.float32), mouth.shape + (3,)), mouth]))
    save(v, f"{out}/Homes/vent.png")
    pw, ph = 90, 150
    pod = np.maximum(blob(pw, ph, 45, 60, 34, 46), capsule(pw, ph, 45, 100, 45, 148, 4, 3))
    pd = shade(pod, (1, .78, .5), core=(1, .95, .75), spec=.7, tex=.03, translucency=.3, outline=.3, seed=43, cells=4)
    save(over(glow(pw, ph, 45, 58, 28, (1, .85, .55), .6), pd), f"{out}/Homes/pod.png")
    bw, bh = 120, 320
    banner = blob(bw, bh, 60, 170, 46, 140, harm=[(1, .1, math.pi / 2)])
    x, y = grid(bw, bh)
    banner = banner * np.clip((y - 40 - 25 * np.abs(np.sin((x - 60) / 18))) / 8 + 1, 0, 1)
    save(shade(banner, (.3, .62, .62), core=(.5, .9, .85), spec=.2, tex=.08, translucency=.25, outline=.35, seed=44, cells=10), f"{out}/Homes/banner.png")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default="Assets/_InnerAbyss2D/Resources/Npcs")
    ap.add_argument("--npcs", action="store_true", help="also paint the old procedural inhabitants (obsolete)")
    a = ap.parse_args()
    if a.npcs:   # superseded on 2026-11-15 by the illustrated sheets (Resources/Npcs/<Name>/concept.png)
        luma(a.out)
        daren(a.out)
        sira(a.out)
        orven(a.out)
    home(a.out, "home_luma", (.86, .45, .5), (1, .7, .65), 51, wide=.9, tall=.85, harm=[(3, .03, .5)])
    home(a.out, "home_daren", (.4, .55, .58), (.6, .8, .78), 52, wide=.85, tall=1.15, harm=[(2, .04, 0)])
    home(a.out, "home_sira", (.5, .72, .82), (.75, .95, 1), 53, wide=1.0, tall=.95, harm=[(6, .025, 0)])
    home(a.out, "home_orven", (.6, .5, .32), (.82, .7, .45), 54, wide=1.15, tall=.8, harm=[(4, .04, .3)])
    home(a.out, "home_common", (.78, .42, .45), (.95, .65, .6), 55, wide=1.0, tall=1.0, harm=[(5, .03, 1.0)])
    home_parts(a.out)


if __name__ == "__main__":
    main()
