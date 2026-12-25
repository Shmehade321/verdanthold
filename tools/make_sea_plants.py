"""Draws the seaweed and coral cards (work/leaf/sea_*.png). Everything here is generated; there is no source art."""
import sys, math, numpy as np
from PIL import Image, ImageDraw, ImageFilter
OUT = sys.argv[1]; S = 1024
def new(): return Image.new('RGBA', (S, S), (0, 0, 0, 0))
def shade(c, k): return tuple(int(max(0, min(255, v * k))) for v in c) + (255,)
def blade(d, pts, w0, w1, c, rib=True):
    """A ribbon through pts, darker at one edge, with a pale rib."""
    n = len(pts); L = []; R = []
    for i, (x, y) in enumerate(pts):
        a = pts[max(0, i - 1)]; b = pts[min(n - 1, i + 1)]; dx, dy = b[0] - a[0], b[1] - a[1]; q = math.hypot(dx, dy) or 1; t = i / (n - 1); w = (w0 + (w1 - w0) * t) * (math.sin(math.pi * min(1, .18 + t * .82)) ** .5 if w1 < 3 else 1)
        L.append((x - dy / q * w, y + dx / q * w)); R.append((x + dy / q * w, y - dx / q * w))
    for i in range(n - 1):
        k = .72 + .38 * i / n; d.polygon([L[i], L[i + 1], pts[i + 1], pts[i]], fill=shade(c, k)); d.polygon([pts[i], pts[i + 1], R[i + 1], R[i]], fill=shade(c, k * .8))
    if rib: d.line(pts, fill=shade(c, 1.35), width=max(2, int(w0 * .16)))
def curve(x, y, a, l, bend, n=18):
    p = [(x, y)]
    for i in range(n): a += bend / n; x += math.cos(a) * l / n; y -= math.sin(a) * l / n; p.append((x, y))
    return p
def blur(a, r): return np.asarray(Image.fromarray((a * 1.).clip(0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r))).astype(np.float32)
def bleed(im):
    a = np.asarray(im).astype(np.float32); m = a[..., 3:] / 255; c = a[..., :3] * m; al = m.copy(); cc = c.copy()
    for r in (2, 6, 18, 60, 200):
        b = np.stack([blur(cc[..., i], r) for i in range(3)], -1); w = blur(al[..., 0] * 255, r)[..., None] / 255; k = (m < .5) & (w > .02) & (al < .02); cc = np.where(k, b / np.maximum(w, 1e-4), cc); al = np.where(k, 1., al)
    out = np.where(m > .02, a[..., :3], cc); return Image.fromarray(np.dstack([out, a[..., 3]]).clip(0, 255).astype(np.uint8), 'RGBA')
def save(im, n): bleed(im.resize((512, 512), Image.LANCZOS)).save(f'{OUT}/sea_{n}.png'); print(n)
def kelp():
    r = np.random.default_rng(4); im = new(); d = ImageDraw.Draw(im); xs = lambda y: S / 2 + 26 * math.sin(y / S * math.tau)
    for i in range(9):
        y = S * (i + .5) / 9; s = 1 if i % 2 else -1; a = math.pi / 2 - s * (.75 + r.random() * .35); c = [(92, 88, 26), (112, 100, 30), (78, 84, 28)][i % 3]
        for off in (-S, 0, S): # tiles from one segment into the next
            blade(d, curve(xs(y), y + off, a, 400 + r.random() * 0 + 20 * (i % 4), s * -.9), 66, 1, c); d.ellipse([xs(y) + s * 16 - 15, y + off - 22, xs(y) + s * 16 + 15, y + off + 14], fill=shade(c, 1.45))
    d.line([(xs(y), y) for y in range(-10, S + 11, 8)], fill=(96, 84, 34, 255), width=18); return im
def grass():
    r = np.random.default_rng(9); im = new(); d = ImageDraw.Draw(im)
    for i in range(26):
        x = S * (.18 + .64 * r.random()); c = [(58, 104, 40), (74, 122, 48), (44, 88, 44), (96, 128, 52)][i % 4]; blade(d, curve(x, S + 6, math.pi / 2 + (S / 2 - x) / S * .5 + (r.random() - .5) * .5, S * (.45 + .5 * r.random()), (r.random() - .5) * 1.1), 17, 1, c)
    return im
def branch(d, r, x, y, a, l, w, c, depth, spread, tip):
    p = curve(x, y, a, l, (r.random() - .5) * .7, 6)
    for i in range(6): d.line([p[i], p[i + 1]], fill=shade(c, .62 + .5 * (1 - depth / 9)), width=max(3, int(w))); e = p[i + 1]; d.ellipse([e[0] - w / 2, e[1] - w / 2, e[0] + w / 2, e[1] + w / 2], fill=shade(c, .62 + .5 * (1 - depth / 9)))
    d.line([(q[0] - w * .22, q[1]) for q in p], fill=shade(c, 1.25), width=max(1, int(w * .22)))
    e = p[-1]
    if depth == 0: d.ellipse([e[0] - w * .8, e[1] - w * .8, e[0] + w * .8, e[1] + w * .8], fill=tip + (255,)); return
    for s in ((-1, 1) if r.random() < .82 else (-1, 0, 1)): branch(d, r, e[0], e[1], a + s * spread * (.6 + .7 * r.random()), l * (.74 + .16 * r.random()), w * .76, c, depth - 1, spread, tip)
def fan(c, tip, seed, depth, spread, w, l, k):
    r = np.random.default_rng(seed); im = new(); d = ImageDraw.Draw(im)
    for i in range(k): branch(d, r, S / 2 + (i - (k - 1) / 2) * 90, S, math.pi / 2 - (i - (k - 1) / 2) * .42, l, w, c, depth, spread, tip)
    return im
save(kelp(), 'kelp'); save(grass(), 'grass'); save(fan((196, 70, 104), (240, 170, 184), 3, 7, .36, 24, 150, 2), 'fan'); save(fan((208, 122, 44), (250, 222, 170), 8, 4, .40, 42, 188, 3), 'horn'); save(fan((112, 74, 168), (206, 186, 236), 14, 3, .20, 60, 215, 3), 'tube')
