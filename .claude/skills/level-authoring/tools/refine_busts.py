"""Refines the cut-out busts of Kael for close-ups: keeps the main figure (drops fragments of neighbour cells), erodes the
light fringe left by the matte, upscales 2x (Lanczos, colour bled under transparent pixels), feathers the alpha edge and
fades the hard bottom cut of the bust. usage: python refine_busts.py <in folder> <out folder>"""
import os, sys, glob
import numpy as np
from PIL import Image, ImageFilter

src, dst = sys.argv[1], sys.argv[2]
os.makedirs(dst, exist_ok=True)


def main_component(mask):
    h, w = mask.shape
    lab = np.zeros(mask.shape, np.int32)
    sizes = [0]
    n = 0
    for y0 in range(h):
        for x0 in range(w):
            if mask[y0, x0] and lab[y0, x0] == 0:
                n += 1
                cnt = 0
                st = [(y0, x0)]
                lab[y0, x0] = n
                while st:
                    y, x = st.pop()
                    cnt += 1
                    for ny, nx in ((y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)):
                        if 0 <= ny < h and 0 <= nx < w and mask[ny, nx] and lab[ny, nx] == 0:
                            lab[ny, nx] = n
                            st.append((ny, nx))
                sizes.append(cnt)
    big = int(np.argmax(sizes))
    keep = np.zeros(mask.shape, bool)
    for k in range(1, n + 1):
        if sizes[k] >= sizes[big] * .08 or k == big:
            keep |= lab == k
    return keep


for f in sorted(glob.glob(os.path.join(src, '*.png'))):
    if f.endswith('_n.png'): continue
    im = Image.open(f).convert('RGBA')
    a = np.asarray(im).astype(np.float32)
    alpha = a[..., 3] > 127
    alpha = main_component(alpha)
    # erode 1 px: the light fringe of the matte
    al = Image.fromarray((alpha * 255).astype(np.uint8)).filter(ImageFilter.MinFilter(3))
    # bleed colour under the transparent pixels (so the upscaled edge never pulls in white)
    rgb = Image.fromarray(a[..., :3].astype(np.uint8))
    bled = rgb.copy()
    m = np.asarray(al) > 0
    cur = np.asarray(rgb).astype(np.float32) * m[..., None]
    wsum = m.astype(np.float32)
    for _ in range(6):
        cur_b = np.asarray(Image.fromarray(np.clip(cur, 0, 255).astype(np.uint8)).filter(ImageFilter.BoxBlur(2))).astype(np.float32)
        w_b = np.asarray(Image.fromarray((wsum * 255).astype(np.uint8)).filter(ImageFilter.BoxBlur(2))).astype(np.float32) / 255.
        fill = (~m) & (w_b > .01)
        est = cur_b / np.maximum(w_b[..., None], 1e-3)
        cur = np.where(fill[..., None], est * 1.0, cur)
        wsum = np.where(fill, 1.0, wsum)
        m = m | fill
    bled = Image.fromarray(np.clip(cur, 0, 255).astype(np.uint8))
    W2, H2 = im.width * 2, im.height * 2
    big_rgb = bled.resize((W2, H2), Image.LANCZOS)
    big_a = al.resize((W2, H2), Image.BICUBIC).filter(ImageFilter.GaussianBlur(1.1))
    A = np.asarray(big_a).astype(np.float32) / 255.
    A = np.clip((A - .5) * 1.6 + .5, 0, 1)    # a crisp but antialiased edge
    # fade the bottom cut of the bust (lower 22 %)
    yy = np.linspace(0, 1, H2)[:, None]
    A = A * np.clip((1 - yy) / .22, 0, 1) ** 1.3
    out = big_rgb.copy()
    out.putalpha(Image.fromarray((A * 255).astype(np.uint8)))
    out.save(os.path.join(dst, os.path.basename(f)))
    print(os.path.basename(f), out.size)
