"""Generate tangent-space normal maps (<name>_n.png) for painted sprites so URP 2D lights shade them
with volume (rounded silhouettes + painted relief), as Light2D normal mapping expects.

Usage (project root, Python 3 + Pillow + numpy + scipy):
  python -I .claude/skills/character-rig/tools/make_normals.py <png or folder> [...] [--round 0.9] [--detail 0.35] [--strength 2.2] [--force]

- Height = rounded "pillow" from the alpha distance field (whole part reads as a cylinder/volume when
  --round is ~1; large single-image enemies look better with 0.5-0.7) + high-passed luminance relief.
- Encoding: RGB = normal * 0.5 + 0.5, +Y up (Unity convention). Transparent pixels = flat (128,128,255).
- Files already ending in _n.png are skipped. Existing outputs are kept unless --force.
- Unity imports *_n.png under Assets/_InnerAbyss2D/Resources as Normal Map via
  Assets/_InnerAbyss2D/Editor/NormalMapImportRules.cs.
"""
import argparse
import os

import numpy as np
from PIL import Image
from scipy import ndimage


def normal_map(path, round_k, detail_k, strength):
    im = Image.open(path).convert("RGBA")
    a = np.asarray(im).astype(np.float32) / 255.0
    rgb, alpha = a[..., :3], a[..., 3]
    inside = alpha > 0.5
    if inside.sum() < 16:
        return None
    dist = ndimage.distance_transform_edt(inside)
    radius = max(1.0, dist.max() * round_k)
    t = np.clip(dist / radius, 0.0, 1.0)
    pillow = np.sqrt(1.0 - (1.0 - t) ** 2)            # circular bevel profile
    lum = rgb @ np.array([0.299, 0.587, 0.114], dtype=np.float32)
    sigma = max(2.0, min(im.size) / 40.0)
    relief = lum - ndimage.gaussian_filter(lum, sigma)  # painted detail only (no global tone)
    # Height in pixels: a true rounded cross-section (slope ~1 near the silhouette, 0 at the centre),
    # flattened by `strength`, plus painted relief scaled to the part size.
    height = pillow * radius + relief * detail_k * radius * 0.6 * inside
    height = ndimage.gaussian_filter(height * (alpha > 0.02), 1.0)
    dx = ndimage.sobel(height, axis=1) / 8.0 * strength * 0.5
    dy = ndimage.sobel(height, axis=0) / 8.0 * strength * 0.5   # image rows go down
    n = np.dstack([-dx, dy, np.ones_like(height)])     # +Y up in texture space
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    flat = alpha <= 0.02
    n[flat] = (0.0, 0.0, 1.0)
    out = ((n * 0.5 + 0.5) * 255.0 + 0.5).astype(np.uint8)
    return Image.fromarray(out, "RGB")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("paths", nargs="+")
    ap.add_argument("--round", type=float, default=0.9)
    ap.add_argument("--detail", type=float, default=0.35)
    ap.add_argument("--strength", type=float, default=2.2)
    ap.add_argument("--force", action="store_true")
    args = ap.parse_args()
    files = []
    for p in args.paths:
        if os.path.isdir(p):
            files += [os.path.join(p, f) for f in sorted(os.listdir(p)) if f.lower().endswith(".png")]
        else:
            files.append(p)
    for f in files:
        if f.lower().endswith("_n.png"):
            continue
        out = f[:-4] + "_n.png"
        if os.path.exists(out) and not args.force:
            print("keep", out)
            continue
        nm = normal_map(f, args.round, args.detail, args.strength)
        if nm is None:
            print("skip (empty)", f)
            continue
        nm.save(out)
        print("wrote", out)


if __name__ == "__main__":
    main()
