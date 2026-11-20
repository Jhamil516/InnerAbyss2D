"""Audit cutout part PNGs for rig readiness (read-only).

Usage (project root):
  python -I .claude/skills/character-rig/tools/audit_parts.py Assets/_InnerAbyss2D/Resources/Characters/Cero
  python -I .claude/skills/character-rig/tools/audit_parts.py <folder> --rig Assets/_InnerAbyss2D/Resources/Characters/Cero_rig.json --out <dir>

Checks per PNG: has a real alpha channel, transparent coverage, painted checkerboard suspicion,
opaque pixels touching the canvas edge (cut parts), semi-transparent fringe ratio, near-black/near-white
halo on the edges. With --rig: bones referencing missing sprites, PNGs no bone uses, pivots outside
[0,1]. With --out: writes a light/dark background contact sheet for visual review.
Automated checks flag suspects only; a human/visual review still decides acceptance.
"""
import argparse
import json
import os

import numpy as np
from PIL import Image, ImageDraw


def checker_score(rgb, alpha):
    """Fraction of opaque area that alternates between two greys in an 8/16 px grid (painted checkerboard)."""
    opaque = alpha > 250
    if opaque.sum() < 400:
        return 0.0
    grey = rgb.mean(axis=2)
    sat = rgb.max(axis=2) - rgb.min(axis=2)
    lowsat = (sat < 12) & opaque
    best = 0.0
    for cell in (8, 10, 16, 20):
        h, w = grey.shape
        yy, xx = np.mgrid[0:h, 0:w]
        parity = ((yy // cell) + (xx // cell)) % 2 == 0
        a = grey[lowsat & parity]
        b = grey[lowsat & ~parity]
        if len(a) < 100 or len(b) < 100:
            continue
        if abs(np.median(a) - np.median(b)) > 12 and a.std() < 10 and b.std() < 10:
            best = max(best, lowsat.sum() / opaque.sum())
    return float(best)


def audit(path):
    im = Image.open(path)
    issues = []
    has_alpha = im.mode in ("RGBA", "LA") or "transparency" in im.info
    im = im.convert("RGBA")
    arr = np.asarray(im).astype(np.int32)
    rgb, a = arr[..., :3], arr[..., 3]
    h, w = a.shape
    coverage = float((a > 8).mean())
    if not has_alpha or coverage > 0.985:
        issues.append("NO_REAL_ALPHA (opaque background)")
    cs = checker_score(rgb, a)
    if cs > 0.15:
        issues.append(f"PAINTED_CHECKERBOARD? ({cs:.0%} of opaque area)")
    edge = np.concatenate([a[0], a[-1], a[:, 0], a[:, -1]])
    edge_px = int((edge > 200).sum())
    if edge_px > 3:
        issues.append(f"TOUCHES_CANVAS_EDGE ({edge_px} opaque px) - part may be cut")
    semi = ((a > 8) & (a < 245)).sum()
    solid = (a >= 245).sum()
    fringe = semi / max(1, solid)
    if fringe > 0.35:
        issues.append(f"HEAVY_SOFT_FRINGE ({fringe:.2f} semi/solid)")
    # halo: edge pixels (alpha 20..200) much darker/brighter than solid interior
    edge_mask = (a > 20) & (a < 200)
    if edge_mask.sum() > 50 and solid > 50:
        lum_edge = rgb[edge_mask].mean()
        lum_in = rgb[a >= 245].mean()
        # Informational: the current art uses an intentional dark outline, so a dark edge is normal.
        # Only a LIGHT halo (white matte from a bad cutout) is a real warning on dark backgrounds.
        if lum_edge > lum_in + 70:
            issues.append("LIGHT_HALO on edges (white matte?)")
    if coverage < 0.002:
        issues.append("ALMOST_EMPTY")
    return {"file": os.path.basename(path), "size": f"{w}x{h}", "coverage": coverage, "issues": issues}, im


def sheet(images, out):
    cell = 180
    cols = 6
    rows = (len(images) + cols - 1) // cols
    canvas = Image.new("RGB", (cols * cell * 2, rows * (cell + 16)), "#808080")
    d = ImageDraw.Draw(canvas)
    for i, (name, im) in enumerate(images):
        thumb = im.copy()
        thumb.thumbnail((cell - 8, cell - 8))
        x, y = (i % cols) * cell * 2, (i // cols) * (cell + 16)
        for j, bg in enumerate(("#f2efe8", "#140a0e")):
            tile = Image.new("RGBA", (cell, cell), bg)
            tile.alpha_composite(thumb, ((cell - thumb.width) // 2, (cell - thumb.height) // 2))
            canvas.paste(tile.convert("RGB"), (x + j * cell, y))
        d.text((x + 3, y + cell + 2), name, fill="#000")
    os.makedirs(out, exist_ok=True)
    p = os.path.join(out, "parts_light_dark.png")
    canvas.save(p)
    return p


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("folder")
    ap.add_argument("--rig")
    ap.add_argument("--out")
    args = ap.parse_args()
    # generated normal maps (*_n.png) are not parts
    files = sorted(f for f in os.listdir(args.folder) if f.lower().endswith(".png") and not f.lower().endswith("_n.png"))
    images, bad = [], 0
    for f in files:
        r, im = audit(os.path.join(args.folder, f))
        images.append((f, im))
        status = "OK " if not r["issues"] else "WARN"
        bad += bool(r["issues"])
        print(f"{status} {r['file']:<24} {r['size']:>10} cov={r['coverage']:.2f} {'; '.join(r['issues'])}")
    if args.rig:
        with open(args.rig, encoding="utf-8") as fh:
            rig = json.load(fh)
        names = {os.path.splitext(f)[0] for f in files}
        used = set()
        bones = {b["name"] for b in rig["bones"]}
        for b in rig["bones"]:
            used.add(b["sprite"])
            if b["sprite"] not in names:
                print(f"RIG  bone '{b['name']}' -> missing sprite '{b['sprite']}.png'")
            if b.get("parent") and b["parent"] not in bones:
                print(f"RIG  bone '{b['name']}' has unknown parent '{b['parent']}'")
            if not all(0 <= v <= 1 for v in b["pivot"]):
                print(f"RIG  bone '{b['name']}' pivot {b['pivot']} outside 0..1")
        for n in sorted(names - used):
            print(f"RIG  unused PNG '{n}.png'")
    if args.out:
        print("sheet:", sheet(images, args.out))
    print(f"{len(files)} parts, {bad} with warnings")


if __name__ == "__main__":
    main()
