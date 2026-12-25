"""Synthesises every sound and music track in the game into assets/audio/*.ogg. Nothing is downloaded or sampled."""
import pathlib, sys
from concurrent.futures import ProcessPoolExecutor
import numpy as np, soundfile as sf
from scipy.signal import butter, sosfilt, fftconvolve
OUT = pathlib.Path(__file__).resolve().parent.parent / "assets/audio"; SR = 44100
def T(d): return np.arange(int(d * SR)) / SR
def F(x, kind, f, order=2): return sosfilt(butter(order, f, kind, fs=SR, output="sos"), x, axis=0)
def N(d, s): return np.random.default_rng(s).normal(size=int(d * SR))
def env(n, a, r):
    e = np.ones(n); a, r = min(int(a * SR), n // 2), min(int(r * SR), n // 2)
    if a: e[:a] = np.linspace(0, 1, a)
    if r: e[-r:] *= np.linspace(1, 0, r) ** 1.5
    return e
def loop(x, fade=.6):
    n = int(fade * SR); w = np.linspace(0, 1, n); w = w[:, None] if x.ndim > 1 else w
    y = x[:-n].copy(); y[:n] = x[:n] * np.sqrt(w) + x[-n:] * np.sqrt(1 - w); return y
def save(name, x, peak=.8):
    x = np.asarray(x, float); x = x / (np.abs(x).max() + 1e-9) * peak
    if not name.startswith(("loop", "music", "radio")): x = x * (env(len(x), .001, .01) if x.ndim == 1 else env(len(x), .001, .01)[:, None])
    with sf.SoundFile(OUT / f"{name}.ogg", "w", SR, 1 if x.ndim == 1 else 2, format="OGG", subtype="VORBIS") as f:
        for i in range(0, len(x), 16384): f.write(x[i:i + 16384])
def mix(d, *parts):
    y = np.zeros(int(d * SR))
    for t0, p in parts: i = int(t0 * SR); n = min(len(p), len(y) - i); y[i:i + n] += p[:n]
    return y
def grains(d, seed, rate, lo, hi, dec, amp=(.3, 1)):
    r = np.random.default_rng(seed); y = np.zeros(int(d * SR) + SR); n = int(rate * d)
    for _ in range(n):
        L = int(r.uniform(.003, .012) * SR); g = r.normal(size=L) * np.exp(-np.arange(L) / (L / dec)); f = r.uniform(lo, hi); g = g * np.cos(2 * np.pi * f * np.arange(L) / SR); i = int(r.uniform(0, d) * SR); y[i:i + L] += g * r.uniform(*amp)
    return y[:int(d * SR)]
def modes(d, fs, decs, amps): t = T(d); return sum(a * np.sin(2 * np.pi * f * t) * np.exp(-t * k) for f, k, a in zip(fs, decs, amps))
def step(mat, v, kind):
    r = np.random.default_rng(hash((mat, kind)) % 1000 + v * 17 if False else sum(map(ord, mat + kind)) * 7 + v * 17); s = int(r.integers(1e6)); p = r.uniform(.92, 1.08); big = {"step": 1, "place": 1.35, "break": 2.0}[kind]; d = .16 * big + .06; t = T(d); e = np.exp(-t * 26 / big); th = np.sin(2 * np.pi * (105 * p * t - 60 * t * t)) * np.exp(-t * 32 / big)
    if mat == "stone": y = F(N(d, s), "bandpass", [900 * p, 4200]) * np.exp(-t * 48 / big) + modes(d, [410 * p, 1130 * p, 2210 * p], [70, 90, 110], [.6, .4, .25]) + th * .8
    elif mat == "grass": y = grains(d, s, 420, 1800, 6500, 4) * np.sin(np.pi * np.minimum(t / d, 1)) ** .7 + th * .5 + F(N(d, s), "bandpass", [700, 3000]) * e * .25
    elif mat == "dirt": y = F(N(d, s), "bandpass", [180, 1100]) * e + grains(d, s, 160, 700, 2400, 5) * .6 + th
    elif mat == "sand": y = F(N(d, s), "bandpass", [1100, 5200]) * np.sin(np.pi * np.minimum(t / d, 1)) ** 1.4 * .8 + th * .35
    elif mat == "snow": y = grains(d, s, 700, 1200, 3600, 7) * np.sin(np.pi * np.minimum(t / d, 1)) + F(N(d, s), "lowpass", 700) * e * .6
    elif mat == "wood": y = modes(d, [178 * p, 392 * p, 655 * p, 1190 * p], [30, 38, 52, 80], [1, .7, .4, .2]) + F(N(d, s), "bandpass", [500, 2600]) * np.exp(-t * 90) * .7
    elif mat == "glass": y = modes(d + .1, [2350 * p, 3480 * p, 5120 * p, 6890 * p], [22, 28, 36, 45], [.6, .5, .35, .2])[:len(t)] + F(N(d, s), "highpass", 3500) * np.exp(-t * 60) * .3
    elif mat == "metal": y = modes(d + .12, [515 * p, 1210 * p, 1987 * p, 3105 * p], [17, 22, 27, 36], [.8, .7, .5, .3])[:len(t)] + F(N(d, s), "bandpass", [1500, 6000]) * np.exp(-t * 90) * .5
    elif mat == "cloth": y = F(N(d, s), "bandpass", [250, 1500]) * np.sin(np.pi * np.minimum(t / d, 1)) ** 2 + th * .4
    elif mat == "leaves": y = grains(d, s, 520, 2600, 8500, 3) * np.sin(np.pi * np.minimum(t / d, 1)) ** .6
    else: y = sum(np.sin(2 * np.pi * (r.uniform(300, 900) * t + r.uniform(300, 1800) * t * t)) * np.exp(-((t - r.uniform(.02, d * .7)) / .018) ** 2) for _ in range(6)) + F(N(d, s), "bandpass", [500, 2500]) * e * .3
    if kind == "break":
        y = y + sum(mix(d, (r.uniform(.02, .16), c)) for c in [grains(.12, s + k, 220, *( (3000, 8000) if mat == "glass" else (500, 3200)), 5) for k in range(3)]) * .7
        if mat == "glass": y = y + sum(mix(d, (r.uniform(.01, .18), modes(.18, [r.uniform(2500, 7000)], [30], [1]))) for _ in range(9)) * .45
    save(f"{kind}_{mat}_{v + 1}", y, {"step": .5, "place": .75, "break": .8}[kind])
def voice(d, f0, formants, wob=5, depth=.02, breath=.1, a=.04, r=.12, seed=1, rough=0):
    t = T(d); f = np.interp(t / d, np.linspace(0, 1, len(f0)), f0) * (1 + depth * np.sin(2 * np.pi * wob * t)); f = f * (1 + rough * F(N(d, seed), "lowpass", 60)); ph = np.cumsum(f) / SR; src = 2 * (ph % 1) - 1 + breath * N(d, seed + 1); y = 0
    for fc, bw, g in formants: y = y + F(src, "bandpass", [max(40, fc - bw), fc + bw]) * g
    return y * env(len(t), a, r)
def one(k):
    if isinstance(k, tuple): return step(*k)
    S = lambda *a, **q: save(k, *a, **q); t = None; r = np.random.default_rng(sum(map(ord, k)))
    if k == "ui": t = T(.07); S(np.sin(2 * np.pi * 620 * t) * np.exp(-t * 70) + np.sin(2 * np.pi * 1240 * t) * np.exp(-t * 110) * .3, .4)
    elif k == "click": S(mix(.12, (0, modes(.06, [1900, 3300], [110, 150], [1, .6])), (.035, modes(.06, [1300, 2600], [110, 150], [.8, .5]))), .6)
    elif k == "pop": t = T(.12); S(np.sin(2 * np.pi * (380 * t + 2600 * t * t)) * np.exp(-t * 34), .6)
    elif k in ("open", "close"):
        d = .45; t = T(d); f = np.linspace(210, 330, len(t)) if k == "open" else np.linspace(320, 200, len(t)); cr = np.sign(np.sin(2 * np.pi * np.cumsum(f * (1 + .1 * F(N(d, 3), "lowpass", 30))) / SR)) * F(N(d, 4), "lowpass", 90); S(F(cr, "bandpass", [400, 2500]) * np.sin(np.pi * t / d) * 1.4 + mix(d, (.0 if k == "open" else .3, modes(.14, [160, 340, 720], [28, 40, 60], [1, .6, .3]))) * .35, .6)
    elif k == "piston": d = .35; t = T(d); S(F(N(d, 5), "bandpass", [600, 3500]) * np.exp(-t * 11) * .6 + mix(d, (.0, modes(.2, [120, 260], [24, 35], [1, .6])), (.14, modes(.2, [180, 420, 900], [28, 40, 60], [1, .6, .3]))), .7)
    elif k == "splash": d = .9; t = T(d); S(F(N(d, 6), "bandpass", [350, 3800]) * np.exp(-t * 7) * (1 - np.exp(-t * 90)) + sum(mix(d, (r.uniform(.05, .6), (lambda q: np.sin(2 * np.pi * (r.uniform(350, 1000) * q + 2500 * q * q)) * np.exp(-q * 45))(T(.1)))) for _ in range(22)) * .3, .8)
    elif k == "swim": d = .5; t = T(d); S(F(N(d, 7), "bandpass", [250, 1700]) * np.sin(np.pi * t / d) ** 2 + sum(mix(d, (r.uniform(.05, .35), (lambda q: np.sin(2 * np.pi * (r.uniform(300, 700) * q + 1500 * q * q)) * np.exp(-q * 50))(T(.1)))) for _ in range(8)) * .3, .6)
    elif k == "hiss": d = .9; t = T(d); S(F(N(d, 8), "highpass", 2500) * np.exp(-t * 4.5), .5)
    elif k == "fuse": d = 3.2; t = T(d); S(F(N(d, 9), "highpass", 3000) * .35 + grains(d, 10, 130, 2500, 7000, 4) * .8, .5)
    elif k == "boom": d = 2.8; t = T(d); S(np.tanh((np.sin(2 * np.pi * (58 * t - 7 * t * t)) * np.exp(-t * 2.8) * 1.4 + F(N(d, 11), "lowpass", 420, 3) * np.exp(-t * 2.4) * 3 + F(N(d, 12), "bandpass", [400, 4000]) * np.exp(-t * 9) * 1.2) * 1.8), .95)
    elif k.startswith("thunder"): d = 6.5; t = T(d); g = np.interp(t, np.linspace(0, d, 40), r.uniform(.2, 1, 40)); S(F(N(d, 13 + len(k)), "lowpass", 160 if k.endswith("1") else 230, 3) * np.exp(-t * .62) * g * 3 + F(N(d, 15), "bandpass", [500, 5000]) * np.exp(-t * (12 if k.endswith("1") else 6)) * .5, .9)
    elif k == "cloth": step("cloth", 9, "place"); import shutil; shutil.move(OUT / "place_cloth_10.ogg", OUT / "cloth.ogg")
    elif k.startswith("cow"): v = int(k[-1]); S(voice(1.7, [118, 150, 146, 132, 104] if v == 1 else [105, 138, 128, 98], [(330, 130, 1), (720, 170, .6), (2100, 350, .12)], 4, .015, .12, .12, .5, 20 + v, .3))
    elif k.startswith("sheep"): v = int(k[-1]); S(voice(.8 + .15 * v, [330, 372, 350, 300], [(640, 170, 1), (1300, 260, .7), (2700, 420, .3)], 10.5, .07, .15, .04, .22, 30 + v))
    elif k.startswith("pig"): v = int(k[-1]); y = voice(.32, [150, 190, 140], [(480, 180, 1), (1250, 320, .6), (2500, 500, .3)], 30, .18, .9, .02, .1, 40 + v); S(mix(.95, (0, y), (.4 + .06 * v, y * .8)))
    elif k.startswith("chicken"): v = int(k[-1]); q = lambda f, d: voice(d, [f, f * 1.18, f * .9], [(1100, 300, 1), (2500, 500, .6)], 22, .05, .25, .008, .04, 50 + v); S(mix(1.0, (0, q(520, .09)), (.17, q(540, .08)), (.33, q(500, .08)), (.5, q(620, .3) * 1.3)))
    elif k.startswith("horse"): d = 1.7; t = T(d); S(voice(d, [900, 1150, 980, 720, 480, 330], [(1200, 420, 1), (2400, 600, .7), (3500, 700, .3)], 11, .07, .35, .03, .5, 60))
    elif k.startswith("deer"): S(voice(.7, [420, 510, 380], [(800, 260, 1), (1700, 400, .5)], 7, .04, .4, .03, .3, 70), .5)
    elif k.startswith("fox"): y = voice(.2, [720, 980, 640], [(1300, 420, 1), (2600, 600, .7)], 20, .05, .5, .01, .08, 80); S(mix(1.0, (0, y), (.3, y * .9), (.62, y * .8)), .55)
    elif k.startswith("rabbit"): S(voice(.14, [1700, 2100, 1800], [(2400, 700, 1)], 20, .03, .6, .01, .05, 90), .25)
    elif k.startswith("dog"): v = int(k[-1]); q = lambda s: voice(.15, [330 + v * 40, 520 + v * 40, 260], [(750, 260, 1), (1500, 350, .7), (2700, 500, .3)], 30, .03, .5, .006, .07, s, .25); S(mix(.75 if v == 1 else .3, *([(0, q(61)), (.33, q(64) * 1.1)] if v == 1 else [(0, q(68))])))
    elif k.startswith("cat"): v = int(k[-1]); S(voice(.62, [520, 760, 730, 480], [(900, 260, 1), (1700, 350, .7), (3100, 500, .3)], 6, .012, .06, .07, .2, 71) if v == 1 else voice(.4, [600, 820, 640], [(1000, 260, 1), (2100, 400, .6)], 7, .012, .05, .05, .15, 74), .6)
    elif k.startswith("bird"):
        v = int(k[-1]); notes = [(.0, 3600, 900, .07), (.12, 4200, -1200, .06), (.22, 3300, 1500, .09), (.36, 4600, -700, .05)] if v == 1 else [(i * .075, 5200 - i * 180, 500, .045) for i in range(6)] if v == 2 else [(0, 2900, 250, .16), (.24, 2300, -200, .22)]
        def c(f, s, d): t = T(d); return np.sin(2 * np.pi * (f * t + s * t * t / d / 2)) * np.sin(np.pi * t / d) ** 1.3
        S(mix(.75, *[(a, c(f, s, d)) for a, f, s, d in notes]), .4)
    elif k.startswith("gull"): v = int(k[-1]); S(np.concatenate([voice(d, [900, 1250, 850], [(1400, 350, 1), (2800, 500, .7)], 9, .015, .12, .03, .08, 81 + i) for i, d in enumerate([.42, .3, .26] if v == 1 else [.5])]), .45)
    elif k == "note_harp": t = T(1.6); S(sum(np.sin(2 * np.pi * 370 * n * t) * np.exp(-t * (2.6 + n * 1.5)) / n ** 1.3 for n in range(1, 8)), .7)
    elif k == "note_bass": t = T(1.4); S(sum(np.sin(2 * np.pi * 92.5 * n * t) * np.exp(-t * (2.4 + n)) / n for n in range(1, 9)), .8)
    elif k == "note_bell": S(modes(2.4, [740, 1487, 2220, 3110, 4440], [1.8, 2.6, 3.8, 5, 7], [1, .5, .35, .2, .12]), .6)
    elif k == "note_drum": t = T(.5); S(np.sin(2 * np.pi * (62 * t + 9 * (1 - np.exp(-t * 22)))) * np.exp(-t * 9) + F(N(.5, 5), "bandpass", [800, 4000]) * np.exp(-t * 90) * .15, .85)
    elif k == "note_flute": t = T(1.1); S((np.sin(2 * np.pi * 370 * t + .06 * np.sin(2 * np.pi * 5 * t)) + .25 * np.sin(2 * np.pi * 740 * t) + .08 * np.sin(2 * np.pi * 1110 * t) + F(N(1.1, 6), "bandpass", [600, 3000]) * .03) * env(len(t), .05, .35), .55)
    elif k.startswith("villager"): v = int(k[-1]); b = [118, 165, 135][v - 1]; S(np.concatenate([voice(.17, [b, b * 1.15], [(620, 120, 1), (1180, 160, .7), (2600, 300, .25)], 5, .01, .06, .03, .05, 95 + v), voice(.26, [b * 1.2, b * .92], [(400, 100, 1), (900 + 500 * (v % 2), 180, .6), (2500, 300, .2)], 5, .01, .06, .02, .12, 99 + v)]), .5)
    elif k.startswith("loop_"): S(amb(k[5:]), .6)
    elif k.startswith("music") or k.startswith("radio"): S(music(k), .75)
def st(d, s): return np.stack([N(d, s), N(d, s + 1)], 1)
def pan(y, p): return np.stack([y * np.cos(p * np.pi / 2), y * np.sin(p * np.pi / 2)], 1)
def amb(k):
    r = np.random.default_rng(len(k) * 31); d = 24.0; t = T(d); x = np.zeros((len(t), 2)); put = lambda i, y, p: x.__setitem__(slice(i, i + len(y)), x[i:i + len(y)] + pan(y, p)) if i + len(y) < len(x) else None; slow = lambda lo, hi, n=24, s=1: np.interp(t, np.linspace(0, d, n), np.random.default_rng(s).uniform(lo, hi, n))[:, None]
    if k == "birds":
        for b in range(9):                                                                  # each bird repeats its own phrase
            base = r.uniform(2300, 5200); ph = [(r.uniform(.05, .16), r.uniform(-.25, .3), r.uniform(0, 45), r.uniform(.04, .16)) for _ in range(r.integers(2, 7))]; p = r.uniform(.05, .95); v = r.uniform(.12, .7); at = r.uniform(0, 5)
            while at < d - 2:
                q = at
                for L, sl, tr, gap in ph: tt = T(L); f = base * (1 + sl * tt / L + .05 * np.sin(2 * np.pi * tr * tt)); put(int(q * SR), np.sin(2 * np.pi * np.cumsum(f) / SR) * np.sin(np.pi * tt / L) ** 1.3 * v * r.uniform(.7, 1), p); q += L + gap
                at += r.uniform(2.2, 7.5)
        ir = st(1.4, 50) * np.exp(-T(1.4) * 5)[:, None]; w = np.stack([fftconvolve(x[:, i], ir[:, i])[:len(x)] for i in (0, 1)], 1); x = x + w / np.abs(w).max() * np.abs(x).max() * .30 + F(st(d, 60), "bandpass", [300, 1600]) * slow(.004, .02)
    elif k == "wind": x = F(st(d, 1), "bandpass", [110, 520]) * slow(.35, 1, 14, 3) + F(st(d, 3), "bandpass", [500, 1700]) * slow(.02, .30, 18, 4)
    elif k == "rain": x = F(st(d, 5), "highpass", 1200) * .16 + F(st(d, 7), "bandpass", [250, 1200]) * .10 + np.stack([grains(d, 8 + i, 420, 1200, 6000, 5) for i in (0, 1)], 1) * .55
    elif k == "crickets":
        for c in range(7):
            f = r.uniform(3600, 5200); p = r.uniform(0, 1); rate = r.uniform(12, 24); on = (np.sin(2 * np.pi * r.uniform(.25, .7) * t + r.uniform(0, 6)) > -.2).astype(float); on = F(on, "lowpass", 8); x += pan(np.sin(2 * np.pi * f * t) * np.clip(np.sin(2 * np.pi * rate * t), 0, 1) ** 2 * on * r.uniform(.05, .35), p)
        x += F(st(d, 9), "bandpass", [200, 900]) * .01
    elif k == "stream": x = F(st(d, 11), "bandpass", [350, 2200]) * slow(.05, .09, 40, 5)
    elif k == "cave": x = F(st(d, 13), "lowpass", 130, 3) * slow(.4, 1, 9, 6) * 1.6; ir = np.exp(-T(2.2) * 2.4) * N(2.2, 14)
    elif k == "fire": x = F(st(d, 15), "bandpass", [90, 480]) * slow(.10, .22, 90, 7) + np.stack([grains(d, 16 + i, 22, 900, 4500, 6, (.2, 1.6)) for i in (0, 1)], 1) * 1.1
    elif k == "deep": x = F(st(d, 17), "lowpass", 240, 3) * slow(.4, 1, 14, 8)
    if k in ("stream", "deep", "cave"):
        for _ in range({"stream": 900, "deep": 70, "cave": 9}[k]):
            f = r.uniform(420, 1500) * (.45 if k == "deep" else 1.5 if k == "cave" else 1); L = r.uniform(.03, .11); tt = T(L); y = np.sin(2 * np.pi * (f * tt + f * r.uniform(1, 6) * tt * tt)) * np.exp(-tt * 40) * r.uniform(.03, .26) * (1 if k == "stream" else 1.2); 
            if k == "cave": y = y + 0; y = np.concatenate([y, np.zeros(int(1.6 * SR))]); y = y + fftconvolve(y, ir)[:len(y)] * .02
            put(int(r.uniform(0, d - 2) * SR), y, r.uniform(0, 1))
    return loop(x, 1.5)
def note(f, d, kind, r):
    t = T(d + 1.6)
    if kind == "piano":
        y = sum(a * np.sin(2 * np.pi * f * h * np.sqrt(1 + .0004 * h * h) * t + r.uniform(0, .3)) * np.exp(-t * (1.1 + .75 * h) * (f / 300) ** .45) for h, a in enumerate((1, .42, .2, .1, .05, .025), 1)); y += F(r.normal(size=len(t)), "bandpass", [400, 1800]) * np.exp(-t * 90) * .02
    elif kind == "pluck": y = sum(a * np.sin(2 * np.pi * f * h * t) * np.exp(-t * (2.2 + 1.5 * h)) for h, a in enumerate((1, .6, .35, .22, .12, .08), 1))
    elif kind == "pad": t = T(d + 2.6); y = sum(a * np.sin(2 * np.pi * f * h * (1 + dt) * t + r.uniform(0, 6)) for h, a in ((1, 1), (2, .28), (3, .10)) for dt in (-.0022, .0, .0025)) / 3; return y * env(len(t), min(2, d * .5), 2.6)
    elif kind == "flute": vib = 1 + .005 * np.sin(2 * np.pi * 5 * t) * np.minimum(t / .5, 1); ph = 2 * np.pi * np.cumsum(f * vib) / SR; y = (np.sin(ph) + .22 * np.sin(2 * ph) + .06 * np.sin(3 * ph) + F(r.normal(size=len(t)), "bandpass", [f * .9, f * 2.2]) * .06); e = np.ones(len(t)); n = int(d * SR); e[n:] = np.exp(-np.arange(len(t) - n) / (SR * .18)); return y * e * env(len(t), .07, .05)
    else: y = np.sin(2 * np.pi * f * t) * np.exp(-t * 5)
    return y * env(len(t), .003, .3)
def music(k):
    """Slow pieces: a chord loop, a rolling figure and a wandering melody that keeps to the chord on strong beats."""
    v = int(k[-1]) + (10 if k.startswith("radio") else 0); r = np.random.default_rng(200 + v * 7); root, bpm, prog, lead, fig = {1: (57, 62, [0, 5, 3, 4], "piano", "piano"), 2: (52, 54, [0, 3, 5, 4], "flute", "pad"), 3: (55, 70, [5, 3, 0, 4], "pluck", "piano"), 4: (50, 50, [0, 4, 5, 3], "piano", "pad"), 5: (53, 66, [0, 2, 3, 4], "flute", "pluck"), 11: (57, 104, [0, 5, 3, 4], "piano", "pluck"), 12: (52, 92, [1, 4, 0, 5], "flute", "pluck")}[v]
    sc = [0, 2, 4, 5, 7, 9, 11]; beat = 60 / bpm; bars = 32 if v < 10 else 24; d = bars * 4 * beat + 5; x = np.zeros((int((d + 4) * SR), 2)); hz = lambda m: 440 * 2 ** ((m - 69) / 12); deg = lambda i: root + sc[i % 7] + 12 * (i // 7)
    def put(at, y, p, g):
        i = int(at * SR); 
        if i + len(y) < len(x): x[i:i + len(y)] += pan(y, p) * g
    cur = 9
    for b in range(bars):
        c = prog[(b // (2 if v in (2, 4) else 1)) % 4]; at = b * 4 * beat; dens = .5 + .5 * np.sin(np.pi * b / bars)
        for j in (0, 2, 4): put(at, note(hz(deg(c + j) - (0 if j else 12)), 4 * beat, "pad", r), .3 + .1 * j, .055)
        if fig != "pad" and b > 1:
            for s in range(8):
                if r.random() < .55 + .4 * dens: put(at + s * beat / 2 + r.uniform(0, .012), note(hz(deg(c + [0, 4, 2, 7, 4, 2, 9, 4][s])), beat * .5, fig, r), .35 + .03 * s, .075 if s % 4 else .1)
        put(at, note(hz(deg(c) - 12), 3.5 * beat, "piano" if fig != "pluck" else "pluck", r), .5, .16)
        if v > 10:
            for s in range(4): q = T(.09); put(at + s * beat, F(r.normal(size=len(q)), "highpass", 5000) * np.exp(-q * 60), .6, .035 if s % 2 else .02); (s % 2 == 0) and put(at + s * beat, np.sin(2 * np.pi * (70 * T(.2) - 90 * T(.2) ** 2)) * np.exp(-T(.2) * 18), .5, .22)
        if 3 < b < bars - 2 and (b // 4) % 3 != 2:
            q = 0
            while q < 4:
                L = r.choice([1, 1, 1.5, 2, .5], p=[.34, .2, .16, .2, .1]); cur = int(np.clip(cur + r.choice([-2, -1, 0, 1, 2], p=[.18, .3, .06, .3, .16]), 6, 15))
                if q in (0, 2) and (cur - c) % 7 not in (0, 2, 4): cur += 1
                if r.random() < .82: put(at + q * beat + r.uniform(0, .02), note(hz(deg(cur)), min(L, 4 - q) * beat * .95, lead, r), .58, .15 if lead != "flute" else .10)
                q += L
    ir = st(2.8, 300 + v) * np.exp(-T(2.8) * 2.3)[:, None]; ir = F(ir, "lowpass", 4200); ir /= np.sqrt((ir ** 2).sum(0)); w = np.stack([fftconvolve(x[:, i], ir[:, i])[:len(x)] for i in (0, 1)], 1); y = x + w * .55
    if v > 10: y = F(y, "bandpass", [160, 5200])
    return y * env(len(y), .05, 3)[:, None]
JOBS = [(m, v, k) for m in ("stone", "grass", "dirt", "sand", "snow", "wood", "glass", "metal", "cloth", "leaves", "water") for k, n in (("step", 4), ("place", 2), ("break", 2)) for v in range(n)] + ["dog_1", "dog_2", "cat_1", "cat_2", "bird_1", "bird_2", "bird_3", "gull_1", "gull_2", "note_harp", "note_bass", "note_bell", "note_drum", "note_flute", "ui", "click", "pop", "open", "close", "piston", "splash", "swim", "hiss", "fuse", "boom", "thunder_1", "thunder_2", "cloth", "cow_1", "cow_2", "sheep_1", "sheep_2", "pig_1", "pig_2", "chicken_1", "chicken_2", "horse_1", "deer_1", "fox_1", "rabbit_1", "villager_1", "villager_2", "villager_3"] + ["loop_" + q for q in ("birds", "wind", "rain", "crickets", "stream", "cave", "fire", "deep")] + [f"music_{i}" for i in range(1, 6)] + ["radio_1", "radio_2"]
if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True); only = sys.argv[1:]; jobs = [j for j in JOBS if not only or any(o in str(j) for o in only)]
    with ProcessPoolExecutor(8) as ex: list(ex.map(one, jobs, chunksize=1))
    print(len(jobs), "sounds")
