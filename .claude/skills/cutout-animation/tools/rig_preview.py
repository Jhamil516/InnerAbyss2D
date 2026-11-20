"""Offline preview of INNER ABYSS cutout clips (CutoutRig2D + CutoutClip2D math, no Unity).

Usage (run from the project root, Python 3 + Pillow):
  python -I .claude/skills/cutout-animation/tools/rig_preview.py Cero run --frames 8 --out <dir>
  python -I .claude/skills/cutout-animation/tools/rig_preview.py Kael attack_fwd --frames 10 --clips <custom.json>
  python -I .claude/skills/cutout-animation/tools/rig_preview.py Cero --list

Writes <out>/<Kind>_<clip>_sheet.png (contact sheet with frame times) and, with --gif, an animated GIF.
Limits: secondary springs (cape, scarf, tail, crest, skirt), procedural run phase/stride, blends
between clips and gameplay overrides from CutoutAnimator2D are NOT simulated. This shows the authored
key poses only; Unity Play Mode remains the visual authority.
"""
import argparse
import json
import math
import os
import sys

from PIL import Image, ImageDraw

RES = os.path.join("Assets", "_InnerAbyss2D", "Resources")
CLIP_FILES = [os.path.join(RES, "Characters", "abyss_clips.json"),
              os.path.join(RES, "Enemies", "enemy_clips.json"),
              os.path.join(RES, "Enemies", "sentinel_clips.json")]


def load_clips(extra):
    clips = {}
    for path in CLIP_FILES + ([extra] if extra else []):
        if not os.path.exists(path):
            continue
        with open(path, encoding="utf-8") as f:
            for c in json.load(f).get("clips", []):
                clips[c["name"]] = c
    return clips


def sample(clip, t):
    """Mirror of CutoutClip2D.Sample: key values REPLACE base; smoothstep unless ease=linear."""
    keys = clip.get("keys", [])
    if not keys:
        return {}
    length = float(clip.get("length", 1.0))
    t = (t % length) if clip.get("loop") else min(max(t, 0.0), length)
    times = [float(k["t"]) for k in keys]
    k1 = len(keys) - 1
    for i, kt in enumerate(times):
        if kt >= t:
            k1 = i
            break
    k0 = max(0, k1 - 1)
    span = times[k1] - times[k0]
    u = 0.0 if span <= 1e-6 else (t - times[k0]) / span
    if clip.get("ease") != "linear":
        u = u * u * (3 - 2 * u)
    base = clip.get("base", {})
    channels = set(base)
    for k in keys:
        channels.update(k.get("p", {}))
    if clip.get("plantFeet"):
        channels.update(["foot_f", "foot_b"])
    a, b = keys[k0].get("p", {}), keys[k1].get("p", {})
    pose = {}
    for ch in channels:
        bv = base.get(ch, 0.0)
        va, vb = a.get(ch, bv), b.get(ch, bv)
        pose[ch] = va + (vb - va) * u
    if clip.get("plantFeet"):
        hips = pose.get("hips", 0.0)
        for s in ("f", "b"):
            pose["foot_" + s] = pose.get("foot_" + s, 0.0) - (hips + pose.get("thigh_" + s, 0.0) + pose.get("shin_" + s, 0.0))
    return pose


def mat(tx, ty, deg, sx=1.0, sy=1.0):
    r = math.radians(deg)
    c, s = math.cos(r), math.sin(r)
    return [[c * sx, -s * sy, tx], [s * sx, c * sy, ty], [0, 0, 1]]


def mul(a, b):
    return [[sum(a[i][k] * b[k][j] for k in range(3)) for j in range(3)] for i in range(3)]


def inv(m):
    a, b, tx = m[0]
    c, d, ty = m[1]
    det = a * d - b * c
    ia, ib, ic, id_ = d / det, -b / det, -c / det, a / det
    return [[ia, ib, -(ia * tx + ib * ty)], [ic, id_, -(ic * tx + id_ * ty)], [0, 0, 1]]


def render(kind, rig, textures, pose, px_per_unit, view, facing=1):
    x0, y0, x1, y1 = view
    w, h = int((x1 - x0) * px_per_unit), int((y1 - y0) * px_per_unit)
    canvas = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    # world -> canvas pixels (y down)
    to_px = [[px_per_unit, 0, -x0 * px_per_unit], [0, -px_per_unit, y1 * px_per_unit], [0, 0, 1]]
    facing_m = mat(0, 0, 0, facing, 1)
    body = mat(pose.get("_x", 0.0), pose.get("_y", 0.0), pose.get("_spin", 0.0))
    world = {}
    ppu = rig["pixelsPerUnit"]
    draws = []
    for b in rig["bones"]:
        parent = b.get("parent") or ""
        if parent:
            local = mat(b["offset"][0], b["offset"][1], pose.get(b["name"], 0.0) + b.get("rot", 0.0))
            m = mul(world[parent], local)
        else:
            local = mat(0, rig["hipsHeight"], pose.get(b["name"], 0.0) + b.get("rot", 0.0))
            m = mul(mul(facing_m, body), local)
        world[b["name"]] = m
        tex = textures.get(b["sprite"])
        if tex is None:
            continue
        tw, th = tex.size
        # sprite pixel (col,row from top) -> sprite local units (pivot at origin, y up), then part scale
        sprite_m = [[1 / ppu, 0, -b["pivot"][0] * tw / ppu], [0, -1 / ppu, (1 - b["pivot"][1]) * th / ppu], [0, 0, 1]]
        full = mul(to_px, mul(m, mul(mat(0, 0, 0, b["scale"][0], b["scale"][1]), sprite_m)))
        draws.append((b["order"], b, tex, full))
    for _, b, tex, full in sorted(draws, key=lambda d: d[0]):
        iv = inv(full)
        layer = tex.transform((w, h), Image.AFFINE, (iv[0][0], iv[0][1], iv[0][2], iv[1][0], iv[1][1], iv[1][2]),
                              resample=Image.BILINEAR)
        tint = b.get("tint") or [1, 1, 1, 1]
        if tint != [1, 1, 1, 1]:
            r, g, bl, a = layer.split()
            r = r.point(lambda v, k=tint[0]: int(v * k))
            g = g.point(lambda v, k=tint[1]: int(v * k))
            bl = bl.point(lambda v, k=tint[2]: int(v * k))
            a = a.point(lambda v, k=tint[3]: int(v * k))
            layer = Image.merge("RGBA", (r, g, bl, a))
        canvas = Image.alpha_composite(canvas, layer)
    return canvas


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("kind", help="Rig name: Cero, Kael, CrimsonSentinel ...")
    ap.add_argument("clip", nargs="?")
    ap.add_argument("--frames", type=int, default=8)
    ap.add_argument("--clips", help="Extra/override clip JSON (same schema) to preview edits before saving")
    ap.add_argument("--out", default=".")
    ap.add_argument("--ppu", type=float, default=160, help="Preview pixels per world unit")
    ap.add_argument("--left", action="store_true", help="Preview facing left")
    ap.add_argument("--gif", action="store_true")
    ap.add_argument("--height", type=float, help="View height in units (default hipsHeight*2.6; raise for the boss)")
    ap.add_argument("--half-width", type=float, help="Half view width in units (widen for long swings/boss)")
    ap.add_argument("--bg", default="#1a0d12", help="Background colour (try a light one too)")
    args = ap.parse_args()

    rig_path = os.path.join(RES, "Characters", f"{args.kind}_rig.json")
    with open(rig_path, encoding="utf-8") as f:
        rig = json.load(f)
    clips = load_clips(args.clips)
    if args.clip is None:
        print(" ".join(sorted(clips)))
        return
    if args.clip not in clips:
        sys.exit(f"Unknown clip '{args.clip}'. Use --list (omit clip) to see names.")
    clip = clips[args.clip]
    textures = {}
    for b in rig["bones"]:
        p = os.path.join(RES, "Characters", args.kind, b["sprite"] + ".png")
        if b["sprite"] not in textures and os.path.exists(p):
            textures[b["sprite"]] = Image.open(p).convert("RGBA")

    height = args.height or rig["hipsHeight"] * 2.6
    # Wide enough for a fully extended arm + sword; widen further with --half-width for big rigs.
    half = height * 0.85 if args.half_width is None else args.half_width
    view = (-half, -0.25, half, height + 0.2)
    length = float(clip.get("length", 1.0))
    n = max(1, args.frames)
    times = [length * i / (n if clip.get("loop") else max(1, n - 1)) for i in range(n)]
    frames = [render(args.kind, rig, textures, sample(clip, t), args.ppu, view, -1 if args.left else 1) for t in times]

    fw, fh = frames[0].size
    cols = min(n, 6)
    rows = math.ceil(n / cols)
    sheet = Image.new("RGBA", (fw * cols, (fh + 18) * rows), args.bg)
    d = ImageDraw.Draw(sheet)
    ground_y = int((view[3] - 0.0) * args.ppu)
    for i, (fr, t) in enumerate(zip(frames, times)):
        cx, cy = (i % cols) * fw, (i // cols) * (fh + 18)
        d.line([(cx, cy + ground_y), (cx + fw, cy + ground_y)], fill="#5a3a44")
        sheet.alpha_composite(fr, (cx, cy))
        d.text((cx + 4, cy + fh + 2), f"t={t:.2f}s", fill="#e8d8dc")
    os.makedirs(args.out, exist_ok=True)
    side = "L" if args.left else "R"
    out = os.path.join(args.out, f"{args.kind}_{args.clip}_{side}_sheet.png")
    sheet.convert("RGB").save(out)
    print(out)
    if args.gif:
        gif_frames = []
        for fr in frames:
            bg = Image.new("RGBA", fr.size, args.bg)
            bg.alpha_composite(fr)
            gif_frames.append(bg.convert("P", palette=Image.ADAPTIVE))
        gp = out.replace("_sheet.png", ".gif")
        gif_frames[0].save(gp, save_all=True, append_images=gif_frames[1:], loop=0,
                           duration=int(1000 * length / n))
        print(gp)


if __name__ == "__main__":
    main()
