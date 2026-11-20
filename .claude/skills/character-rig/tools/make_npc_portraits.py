"""Square dialogue portraits (head and shoulders) cut from each NPC's illustrated concept art.
usage: python make_portraits.py <Resources/Npcs dir> <out dir or 'write'> """
import sys, os, numpy as np
from PIL import Image
root, out = sys.argv[1], sys.argv[2]
# per NPC framing: (top offset, side) as fractions of the figure's opaque height
FRAME = {'Luma': (.17, .52), 'Daren': (.05, .46), 'Sira': (.05, .46), 'Orven': (.06, .46)}
prev = Image.new('RGBA', (4 * 260, 260), (30, 14, 20, 255))
for i, n in enumerate(FRAME):
    im = Image.open(os.path.join(root, n, 'concept.png')).convert('RGBA'); a = np.array(im)[:, :, 3]
    ys, xs = np.nonzero(a > 40); y0, y1 = ys.min(), ys.max(); H = y1 - y0
    fo, fs = FRAME[n]; side = int(H * fs); top = y0 + int(H * fo)
    bx = np.nonzero(a[top:top + side] > 40)[1]; cx = int(np.median(bx))
    box = (cx - side // 2, top, cx - side // 2 + side, top + side)
    c = im.crop(box).resize((256, 256), Image.LANCZOS)   # crop pads with transparency where outside
    if out == 'write': c.save(os.path.join(root, n, 'portrait.png'))
    prev.alpha_composite(c, (i * 260 + 2, 2))
    print(n, box)
if out != 'write': prev.save(os.path.join(out, 'portraits_preview.png'))
