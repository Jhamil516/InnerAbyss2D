"""Builds the runtime sprites of the «Ante la cavidad» main menu (INNER ABYSS 2D).

Sources (concept by Codex, 2026-12-09):
  09_docs/UI_Character_Poses_2026-12-09/References/Background_05_Ante_La_Cavidad.png
  09_docs/UI_Character_Poses_2026-12-09/Characters/Pose_05_Pair_Rear_Concept.png
Output: Assets/_InnerAbyss2D/Resources/UI/Abyss/MenuCavern/*.png (loaded as UI/Abyss/MenuCavern/<name>).
The interface shapes (focus membrane, lines, glows) are drawn here at 2x their 1920x1080 size.
usage: python -I build_menu_cavern_assets.py <projectRoot>
"""
import math
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(sys.argv[1]) if len(sys.argv) > 1 else Path("a:/Unity_Projects/InnerAbyss2D")
SRC = ROOT / "09_docs/UI_Character_Poses_2026-12-09"
OUT = ROOT / "Assets/_InnerAbyss2D/Resources/UI/Abyss/MenuCavern"
W, H = 1920, 1080


def save(im, name):
    OUT.mkdir(parents=True, exist_ok=True)
    im.save(OUT / (name + ".png"), optimize=True)
    print(name, im.size)


def background():
    im = Image.open(SRC / "References/Background_05_Ante_La_Cavidad.png").convert("RGB")
    # 1672x941 is 16:9 within 0.05 %: a plain resize, no visible distortion
    im = im.resize((W, H), Image.Resampling.LANCZOS).convert("RGBA")
    # the concept's grading: a light veil on the left (title) and a deeper one on the right (menu)
    shade = Image.new("L", (W, 1))
    for x in range(W):
        t = x / W
        shade.putpixel((x, 0), max(int(48 * max(0, 1 - t / .45)), int(70 * max(0, (t - .67) / .33))))
    veil = Image.new("RGBA", (W, H), (8, 3, 9, 0))
    veil.putalpha(shade.resize((W, H)))
    save(Image.alpha_composite(im, veil).convert("RGB"), "cavern_bg")


def pair():
    raw = Image.open(SRC / "Characters/Pose_05_Pair_Rear_Concept.png").convert("RGBA")
    a = raw.getchannel("A")
    # stray translucent pixels the generator left around the silhouettes (same cut as the concept)
    a = a.point(lambda v: 0 if v < 26 else min(255, round((v - 26) * 255 / 229)))
    # defringe: pull the outline one pixel in and soften it, so no coloured halo reads against the cavern
    a = a.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(.7))
    raw.putalpha(a)
    bbox = a.point(lambda v: 255 if v > 16 else 0).getbbox()
    raw = raw.crop(bbox)
    height = 640                                     # 2x the 320 px of the 1080p composition
    raw = raw.resize((round(raw.width * height / raw.height), height), Image.Resampling.LANCZOS)
    save(raw, "cavern_pair")


def radial(size, power=1.6):
    im = Image.new("RGBA", (size, size), (255, 255, 255, 0))
    px = im.load()
    c = (size - 1) / 2
    for y in range(size):
        for x in range(size):
            d = min(1.0, math.hypot(x - c, y - c) / c)
            px[x, y] = (255, 255, 255, int(255 * (1 - d) ** power))
    return im


def glow_dot():
    size = 64
    im = radial(size, 2.2)
    d = ImageDraw.Draw(im)
    d.ellipse((24, 24, 40, 40), fill=(255, 255, 255, 255))
    save(im.filter(ImageFilter.GaussianBlur(.6)), "glow_dot")


def shade_h():
    im = Image.new("RGBA", (256, 4), (255, 255, 255, 0))
    for x in range(256):
        t = x / 255
        for y in range(4):
            im.putpixel((x, y), (255, 255, 255, int(255 * t * t * (3 - 2 * t))))
    save(im, "shade_h")


def supersample(w, h, draw, k=2):
    big = Image.new("RGBA", (w * k, h * k), (0, 0, 0, 0))
    draw(big, k)
    return big.resize((w, h), Image.Resampling.LANCZOS)


def focus_membrane():
    # the concept's polygon at 2x: an organic tip on the left, a slanted cut on the right
    S, pad = 2, 8
    w, h = 471 * S + 2 * pad, 56 * S + 2 * pad
    pts = [(-27 + 27, 20 + 5), (7 + 27, -4 + 5), (430 + 27, -5 + 5), (444 + 27, 50 + 5), (8 + 27, 51 + 5)]
    pts = [(x * S + pad, y * S + pad) for x, y in pts]

    def draw(im, k):
        q = [(x * k, y * k) for x, y in pts]
        mask = Image.new("L", im.size, 0)
        ImageDraw.Draw(mask).polygon(q, fill=255)
        fill = Image.new("RGBA", im.size)
        fp = fill.load()
        for x in range(im.size[0]):
            t = x / im.size[0]
            col = (int(92 - 34 * t), int(33 - 9 * t), int(40 - 10 * t), int(222 - 40 * t))
            for y in range(im.size[1]):
                fp[x, y] = col
        im.paste(fill, (0, 0), mask)
        veins = Image.new("RGBA", im.size)
        d = ImageDraw.Draw(veins, "RGBA")
        # faint veins inside the membrane (own layer: ImageDraw would overwrite the fill's alpha)
        for j, (y0, amp, ph) in enumerate(((.2, .05, 0.0), (.84, .04, 1.7))):   # above and below the letters
            line = []
            for i in range(0, 101):
                t = i / 100
                x = q[1][0] + (q[2][0] - q[1][0]) * t * .96
                y = im.size[1] * (y0 + amp * math.sin(t * 7.0 + ph) * (1 - t))
                line.append((x, y))
            d.line(line, fill=(206, 128, 112, 52 - j * 14), width=2 * k)
        im.alpha_composite(veins)
        d = ImageDraw.Draw(im, "RGBA")
        # cyan breath at the tip
        tip = radial(64 * k, 2.0)
        tip = tip.resize((150 * k, 90 * k))
        tint = Image.new("RGBA", tip.size, (110, 214, 202, 0))
        tint.putalpha(tip.getchannel("A").point(lambda v: v * 60 // 255))
        layer = Image.new("RGBA", im.size)
        layer.paste(tint, (int(q[0][0] - 40 * k), int(q[0][1] - 45 * k)))
        layer.putalpha(Image.composite(layer.getchannel("A"), Image.new("L", im.size, 0), mask))
        im.alpha_composite(layer)
        d.line(q + [q[0]], fill=(184, 108, 94, 232), width=2 * k * S // 2 + k)

    save(supersample(w, h, draw), "focus_membrane")


def row_line():
    S = 2
    w, h = 440 * S, 8 * S

    def draw(im, k):
        d = ImageDraw.Draw(im, "RGBA")
        y = im.size[1] // 2
        for x in range(im.size[0]):
            t = x / im.size[0]
            edge = min(1, t / .06, (1 - t) / .1)
            d.point((x, y), fill=(153, 98, 92, int(150 * edge)))
            d.point((x, y + 1), fill=(153, 98, 92, int(150 * edge)))
            d.point((x, y - 1), fill=(153, 98, 92, int(60 * edge)))
        cx = int(im.size[0] * .5)
        d.ellipse((cx - 3 * k, y - 3 * k, cx + 3 * k, y + 3 * k), fill=(172, 128, 118, 190))

    save(supersample(w, h, draw), "row_line")


def title_line():
    S = 2
    w, h = 580 * S, 14 * S

    def draw(im, k):
        d = ImageDraw.Draw(im, "RGBA")
        n = im.size[0]
        pts = []
        for x in range(0, n, 2):
            t = x / n
            y = im.size[1] / 2 + (math.sin(t * 9.0) * 1.6 + math.sin(t * 23.0 + 1) * .7) * k
            pts.append((x, y))
        for i in range(len(pts) - 1):
            t = pts[i][0] / n
            edge = min(1, t / .05, (1 - t) / .18)
            d.line((pts[i], pts[i + 1]), fill=(176, 84, 78, int(225 * edge)), width=2 * k)

    save(supersample(w, h, draw), "title_line")


if __name__ == "__main__":
    background()
    pair()
    save(radial(256, 1.6), "soft_glow")
    glow_dot()
    shade_h()
    focus_membrane()
    row_line()
    title_line()
