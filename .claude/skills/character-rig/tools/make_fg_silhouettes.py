"""Out-of-focus foreground silhouettes for INNER ABYSS rooms (transition art, not final illustration).

Writes Resources/World/Layers/fg_hang_<n>.png (hang from the top edge), fg_mound_<n>.png (rise from
the bottom edge) and fg_side_<n>.png (root curtains on a side edge). Near-black crimson masses with a
faint inner rim, soft blurred edges (they sit in front of the camera focus plane).
usage: python make_fg_silhouettes.py <Resources/World/Layers dir>
"""
import math, os, sys, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = sys.argv[1]
BASE = np.array([22, 7, 11], dtype=np.float32)      # near-black crimson
RIM = np.array([92, 26, 38], dtype=np.float32)      # inner rim catching the cavity light


def tube(draw, pts, r0, r1):
    """A tapered organic tube through a polyline."""
    n = len(pts)
    for i in range(n):
        t = i / max(1, n - 1)
        r = r0 + (r1 - r0) * t
        x, y = pts[i]
        draw.ellipse([x - r, y - r, x + r, y + r], fill=255)


def curve(p0, p1, bend, steps=90, wiggle=0.0, seed=0):
    rnd = random.Random(seed)
    ph = rnd.random() * 6.28
    (x0, y0), (x1, y1) = p0, p1
    mx, my = (x0 + x1) / 2, (y0 + y1) / 2
    nx, ny = -(y1 - y0), (x1 - x0)
    ln = math.hypot(nx, ny) or 1
    cx, cy = mx + nx / ln * bend, my + ny / ln * bend
    pts = []
    for i in range(steps):
        t = i / (steps - 1)
        x = (1 - t) ** 2 * x0 + 2 * (1 - t) * t * cx + t * t * x1
        y = (1 - t) ** 2 * y0 + 2 * (1 - t) * t * cy + t * t * y1
        w = math.sin(t * 9 + ph) * wiggle * t
        pts.append((x + nx / ln * w, y + ny / ln * w))
    return pts


def finish(mask, name, blur=7):
    m = mask.filter(ImageFilter.GaussianBlur(2))
    a = np.asarray(m, dtype=np.float32) / 255.0
    # inner rim: distance-ish falloff from the edge (blurred mask minus a more eroded copy)
    inner = np.asarray(mask.filter(ImageFilter.MinFilter(25)).filter(ImageFilter.GaussianBlur(18)), dtype=np.float32) / 255.0
    rim = np.clip(a - inner, 0, 1) ** 1.4
    h, w = a.shape
    # subtle vertical tonal variation so large masses are not flat cut-outs
    grad = np.linspace(0.85, 1.1, h, dtype=np.float32)[:, None]
    rgb = BASE[None, None, :] * grad[..., None] + (RIM - BASE)[None, None, :] * rim[..., None] * 0.55
    img = np.dstack([np.clip(rgb, 0, 255), a * 255]).astype(np.uint8)
    out = Image.fromarray(img, "RGBA").filter(ImageFilter.GaussianBlur(blur))
    out.save(os.path.join(OUT, name + ".png"))
    print("wrote", name, out.size)


def hang(idx, seed):
    rnd = random.Random(seed)
    W, H = 900, 1100
    mask = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(mask)
    # a heavy lobed mass across the top
    for i in range(9):
        t = i / 8
        env = math.sin(math.pi * (0.08 + 0.84 * t)) ** 0.8
        cx = 140 + t * (W - 280) + rnd.uniform(-20, 20)
        r = (60 + 140 * env) * rnd.uniform(0.85, 1.1)
        d.ellipse([cx - r * 0.75, -r * 0.6, cx + r * 0.75, r * 0.9 + 90 * env + rnd.uniform(0, 50)], fill=255)
    # hanging veins / strands with bulbs
    for k in range(rnd.randint(4, 6)):
        x = rnd.uniform(240, W - 240)
        ln = rnd.uniform(420, 980)
        pts = curve((x, 150), (x + rnd.uniform(-140, 140), ln), rnd.uniform(-90, 90), wiggle=rnd.uniform(6, 20), seed=seed + k)
        tube(d, pts, rnd.uniform(34, 56), rnd.uniform(9, 15))
        if rnd.random() < 0.6:
            bx, by = pts[-1]
            br = rnd.uniform(16, 34)
            d.ellipse([bx - br, by - br, bx + br, by + br * 1.3], fill=255)
    finish(mask, f"fg_hang_{idx}")


def mound(idx, seed):
    rnd = random.Random(seed)
    W, H = 1000, 800
    mask = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(mask)
    for i in range(9):
        t = i / 8
        env = math.sin(math.pi * (0.08 + 0.84 * t)) ** 0.8
        cx = 150 + t * (W - 300) + rnd.uniform(-20, 20)
        r = (70 + 190 * env) * rnd.uniform(0.85, 1.1)
        d.ellipse([cx - r * 0.75, H - r * 1.1 - 40 * env, cx + r * 0.75, H + r * 0.6], fill=255)
    # polyp stalks and curling fronds rising out of the mound
    for k in range(rnd.randint(4, 7)):
        x = rnd.uniform(260, W - 260)
        top = rnd.uniform(60, 380)
        pts = curve((x, H - 120), (x + rnd.uniform(-160, 160), top), rnd.uniform(-120, 120), wiggle=rnd.uniform(4, 14), seed=seed * 3 + k)
        tube(d, pts, rnd.uniform(28, 44), rnd.uniform(8, 13))
        if rnd.random() < 0.55:
            bx, by = pts[-1]
            br = rnd.uniform(18, 36)
            d.ellipse([bx - br, by - br * 1.2, bx + br, by + br], fill=255)
    finish(mask, f"fg_mound_{idx}")


def side(idx, seed):
    rnd = random.Random(seed)
    W, H = 600, 1400
    mask = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(mask)
    # thick wall mass on the left edge with a lumpy inner contour
    for i in range(11):
        t = i / 10
        env = math.sin(math.pi * (0.06 + 0.88 * t)) ** 0.8
        cy = 150 + t * (H - 300) + rnd.uniform(-20, 20)
        r = (70 + 150 * env) * rnd.uniform(0.85, 1.1)
        d.ellipse([-r * 0.6, cy - r * 0.8, r * 0.9 + 60 * env, cy + r * 0.8], fill=255)
    # roots reaching into the room
    for k in range(rnd.randint(3, 5)):
        y = rnd.uniform(320, H - 320)
        pts = curve((120, y), (rnd.uniform(320, 560), y + rnd.uniform(-260, 260)), rnd.uniform(-120, 120), wiggle=rnd.uniform(5, 15), seed=seed * 7 + k)
        tube(d, pts, rnd.uniform(30, 46), rnd.uniform(8, 13))
    finish(mask, f"fg_side_{idx}")


if __name__ == "__main__":
    for i, s in enumerate((11, 29, 47)):
        hang(i, s)
    for i, s in enumerate((13, 31, 53)):
        mound(i, s)
    for i, s in enumerate((17, 37)):
        side(i, s)
