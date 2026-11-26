"""Paints the «living city» plate of the ending «La creación» (C5, the human world BEFORE the infection reaches it).
A dusk skyline in four layers of atmospheric depth: gradient sky with a low sun, haze between layers, lit windows,
antennas and setbacks, a river of street lights at the bottom. Deterministic (seeded).
usage: python paint_living_city.py <out.png>"""
import sys
import numpy as np
from PIL import Image, ImageFilter

W, H = 1920, 1080
rng = np.random.default_rng(1207)
out = sys.argv[1]

y = np.linspace(0, 1, H)[:, None]
x = np.linspace(0, 1, W)[None, :]
# sky: deep blue at the top -> violet -> warm amber at the horizon
top, mid, low = np.array([22, 30, 62]), np.array([96, 70, 118]), np.array([238, 168, 112])
t = np.clip(y / .62, 0, 1)
t3 = np.broadcast_to(t, (H, W))[..., None]
sky = np.where(t3 < .55, top + (mid - top) * (t3 / .55), mid + (low - mid) * ((t3 - .55) / .45)).astype(np.float32)
# the low sun and its glow
sx, sy = .63, .60
d = np.sqrt(((x - sx) * 1.78) ** 2 + (y - sy) ** 2)
sky += (np.exp(-(d / .22) ** 2) * 70)[..., None] * np.array([1, .75, .45])
sky += (np.exp(-(d / .035) ** 2) * 120)[..., None] * np.array([1, .9, .7])
# thin clouds
for _ in range(9):
    cy, cx, cw = rng.uniform(.12, .5), rng.uniform(-.1, 1.1), rng.uniform(.15, .4)
    band = np.exp(-((y - cy) / .012) ** 2) * np.exp(-((x - cx) / cw) ** 2)
    sky += (band * 38)[..., None] * np.array([1, .8, .75])
img = sky


def blur(a, r):
    return np.asarray(Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r))) / 255.


def skyline(base, height, count, color, haze, windows, seed, sharp):
    r = np.random.default_rng(seed)
    alpha = np.zeros((H, W), np.float32)
    lit = np.zeros((H, W), np.float32)
    foot = int(base * H)
    px = -20
    while px < W + 20:
        bw = int(r.uniform(.6, 1.4) * W / count)
        bh = int(r.uniform(.35, 1.0) * height * H)
        top_y = foot - bh
        x0, x1 = px, min(W, px + bw)
        if x1 > 0:
            alpha[max(0, top_y):, max(0, x0):x1] = 1
            if r.random() < .45:   # setback crown and antenna
                cw = bw // 2
                cx0 = x0 + (bw - cw) // 2
                ch = int(bh * r.uniform(.06, .14))
                alpha[max(0, top_y - ch):max(0, top_y), max(0, cx0):max(0, cx0 + cw)] = 1
                if r.random() < .6:
                    ax = cx0 + cw // 2
                    alpha[max(0, top_y - ch - int(bh * .12)):max(0, top_y - ch), max(0, ax - 1):max(0, ax + 2)] = 1
            if windows > 0:
                for wy in range(max(0, top_y + 10), H - 6, 14):
                    for wx in range(max(0, x0 + 6), x1 - 6, 11):
                        if r.random() < windows:
                            lit[wy:wy + 6, wx:wx + 5] = r.uniform(.5, 1.0)
        px += bw + int(r.uniform(0, .25) * W / count)
    if not sharp:
        alpha = blur(alpha, 1.4)
    glow = blur(lit, 2.2)
    rgb = np.zeros((H, W, 3), np.float32) + np.array(color, np.float32)
    rgb = rgb + lit[..., None] * np.array([255, 205, 130]) * .95 + glow[..., None] * np.array([255, 170, 90]) * .55
    rgb = rgb * (1 - haze) + np.array([226, 160, 128]) * haze
    return rgb, alpha


layers = [  # base, height, count, color, haze, windows, seed, sharp
    (.70, .30, 26, (70, 58, 92), .62, .05, 11, False),
    (.78, .38, 18, (48, 38, 66), .42, .12, 12, False),
    (.88, .46, 12, (30, 24, 44), .22, .22, 13, True),
    (1.0, .52, 8, (14, 11, 22), .06, .30, 14, True),
]
for base, h, n, col, haze, win, seed, sharp in layers:
    rgb, a = skyline(base, h, n, col, haze, win, seed, sharp)
    img = img * (1 - a[..., None]) + rgb * a[..., None]
    band = np.exp(-((y - base + .02) / .05) ** 2)
    img = img * (1 - band[..., None] * .25) + np.array([236, 170, 130]) * band[..., None] * .25

# a river of street lights along the bottom
lights = np.zeros((H, W), np.float32)
for i in range(420):
    lx, ly = int(rng.uniform(0, W - 2)), int(rng.uniform(.93, .995) * H)
    lights[ly:ly + 2, lx:lx + 2] = rng.uniform(.4, 1)
img = img + blur(lights, 1.6)[..., None] * np.array([255, 190, 110]) * 1.4
img = img + rng.normal(0, 3.2, img.shape)
v = 1 - .38 * (((x - .5) * 1.6) ** 2 + ((y - .52) * 1.2) ** 2)
img = img * np.clip(v, .55, 1)[..., None]
Image.fromarray(np.clip(img, 0, 255).astype(np.uint8)).save(out)
print('living city painted', out)
