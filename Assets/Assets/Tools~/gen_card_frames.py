"""Kart ön çerçeveleri: renge göre girdaplı zemin, metalik altın süslü çerçeve, köşe taşları, üstte kalkan amblem.
Yazı yerleri eski düzenle aynıdır (isim 60,40-690,130 / görsel 60,150-690,600 / tip 140,612-610,662 /
açıklama 60,675-690,990 / maliyet 10,10-120,120). Kullanım: python gen_card_frames.py <Assets/Assets klasörü>"""
import sys, os, math
from PIL import Image, ImageDraw, ImageFilter

ROOT = sys.argv[1]
W, H = 750, 1050
SS = 2
PARCH = (238, 228, 200, 255)
DARK = (24, 20, 30, 255)

# tür: (koyu, açık) girdap renkleri ve taş rengi
TYPES = {
    "utility": ((18, 62, 28), (70, 150, 60), (90, 210, 90)),      # yeşil: ana
    "defense": ((14, 36, 84), (50, 110, 190), (80, 160, 240)),    # mavi: savaş
    "attack":  ((70, 10, 14), (170, 40, 40), (240, 70, 70)),      # kırmızı: savunma / tepki
    "white":   ((120, 118, 128), (226, 224, 232), (250, 250, 255)),  # beyaz: özel
}

def swirl(dark, light):
    """Merkezden dönen girdap bantları."""
    im = Image.new("RGB", (W, H)); px = im.load()
    cx, cy = W / 2, H * 0.42
    for y in range(H):
        for x in range(W):
            dx, dy = x - cx, y - cy
            r = math.hypot(dx, dy) + 1
            a = math.atan2(dy, dx)
            t = 0.5 + 0.5 * math.sin(a * 3 + math.log(r) * 3.2)
            v = 1 - min(1, r / 900) * 0.55          # kenarlara doğru koyulaşır
            c = tuple(int((dark[i] + (light[i] - dark[i]) * t * 0.75) * v) for i in range(3))
            px[x, y] = c
    return im.filter(ImageFilter.GaussianBlur(3))

def gold_lut(n):
    stops = [(0.0, (250, 224, 140)), (0.3, (186, 136, 48)), (0.5, (248, 214, 124)), (0.75, (160, 110, 34)), (1.0, (236, 196, 104))]
    out = []
    for i in range(n):
        t = i / (n - 1)
        for j in range(len(stops) - 1):
            if stops[j][0] <= t <= stops[j + 1][0]:
                u = (t - stops[j][0]) / (stops[j + 1][0] - stops[j][0])
                out.append(tuple(int(stops[j][1][k] + (stops[j + 1][1][k] - stops[j][1][k]) * u) for k in range(3)) + (255,))
                break
    return out

def metal_layer(size):
    w, h = size
    lut = gold_lut(w + h)
    g = Image.new("RGBA", size); px = g.load()
    for y in range(h):
        for x in range(w):
            px[x, y] = lut[x + y]
    return g

GOLD_IMG = None

def paint_gold(im, mask):
    global GOLD_IMG
    if GOLD_IMG is None or GOLD_IMG.size != im.size:
        GOLD_IMG = metal_layer(im.size)
    im.paste(GOLD_IMG, (0, 0), mask)

def corner(md, k, x, y, sx, sy):
    """Köşe süsü: kenar boyunca incelen iki sivri kol ve köşegen yönde kıvrık uç."""
    md.polygon([(k(x), k(y)), (k(x + sx * 110), k(y)), (k(x + sx * 40), k(y + sy * 12))], fill=255)
    md.polygon([(k(x), k(y)), (k(x), k(y + sy * 110)), (k(x + sx * 12), k(y + sy * 40))], fill=255)
    md.polygon([(k(x), k(y)), (k(x + sx * 34), k(y + sy * 20)), (k(x + sx * 44), k(y + sy * 44)), (k(x + sx * 20), k(y + sy * 34))], fill=255)

def bracket(md, k, x, y, sx, sy, L=46):
    """Görsel penceresinin köşelerinde altın köşebent."""
    md.polygon([(k(x - sx * 4), k(y - sy * 4)), (k(x + sx * L), k(y - sy * 4)), (k(x + sx * L * 0.6), k(y + sy * 8)),
                (k(x + sx * 8), k(y + sy * 8)), (k(x + sx * 8), k(y + sy * L * 0.6)), (k(x - sx * 4), k(y + sy * L))], fill=255)

def gem(d, k, cx, cy, r, col):
    light = tuple(min(255, int(c * 1.3) + 40) for c in col)
    darkc = tuple(int(c * 0.55) for c in col)
    d.ellipse([k(cx - r - 5), k(cy - r - 5), k(cx + r + 5), k(cy + r + 5)], fill=(120, 86, 28, 255))
    d.ellipse([k(cx - r), k(cy - r), k(cx + r), k(cy + r)], fill=darkc + (255,))
    d.ellipse([k(cx - r * 0.8), k(cy - r * 0.85), k(cx + r * 0.6), k(cy + r * 0.5)], fill=col + (255,))
    d.ellipse([k(cx - r * 0.5), k(cy - r * 0.6), k(cx - r * 0.05), k(cy - r * 0.2)], fill=light + (255,))

def shield(md, d, k, cx, cy, s, col):
    pts = [(-1, -0.9), (1, -0.9), (1, 0.1), (0, 1), (-1, 0.1)]
    md.polygon([(k(cx + px * s), k(cy + py * s)) for px, py in pts], fill=255)
    inner = [(-0.7, -0.62), (0.7, -0.62), (0.7, 0.05), (0, 0.7), (-0.7, 0.05)]
    d.polygon([(k(cx + px * s), k(cy + py * s)) for px, py in inner], fill=col + (255,))

def frame(name, dark, light, gemcol):
    base = swirl(dark, light).convert("RGBA").resize((W * SS, H * SS))
    im = base; d = ImageDraw.Draw(im)
    k = lambda v: int(v * SS)
    # Görsel penceresinde girdap görünür (kod ikonu çerçevenin üstüne koyar); hafif karartma
    win = Image.new("RGBA", im.size, (0, 0, 0, 0)); ImageDraw.Draw(win).rectangle([k(60), k(150), k(690), k(600)], fill=(0, 0, 0, 70))
    im.alpha_composite(win)
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([k(60), k(40), k(690), k(130)], k(18), fill=PARCH)
    d.rounded_rectangle([k(60), k(675), k(690), k(990)], k(18), fill=PARCH)
    d.rounded_rectangle([k(140), k(612), k(610), k(662)], k(16), fill=DARK)
    mask = Image.new("L", im.size, 0); md = ImageDraw.Draw(mask)
    md.rounded_rectangle([k(5), k(5), k(W - 6), k(H - 6)], k(34), outline=255, width=k(14))
    md.rounded_rectangle([k(26), k(26), k(W - 27), k(H - 27)], k(22), outline=255, width=k(3))
    for box, r in (((60, 40, 690, 130), 18), ((60, 675, 690, 990), 18), ((140, 612, 610, 662), 16)):
        md.rounded_rectangle([k(v) for v in box], k(r), outline=255, width=k(5))
    md.rectangle([k(60), k(150), k(690), k(600)], outline=255, width=k(6))
    for (x, y, sx, sy) in ((60, 150, 1, 1), (690, 150, -1, 1), (60, 600, 1, -1), (690, 600, -1, -1)):
        bracket(md, k, x, y, sx, sy)
    for (x, y, sx, sy) in ((W - 18, 18, -1, 1), (18, H - 18, 1, -1), (W - 18, H - 18, -1, -1)):
        corner(md, k, x, y, sx, sy)
    # maliyet dairesi zemini ve halkası
    md.ellipse([k(4), k(4), k(126), k(126)], fill=255)
    # üst ortada kalkan amblem ve alt ortada küçük taş yuvası
    pts = [(-1, -0.9), (1, -0.9), (1, 0.1), (0, 1), (-1, 0.1)]
    md.polygon([(k(W / 2 + px * 24), k(20 + py * 24)) for px, py in pts], fill=255)
    paint_gold(im, mask)
    d = ImageDraw.Draw(im)
    d.ellipse([k(14), k(14), k(116), k(116)], fill=DARK)
    inner = [(-0.66, -0.6), (0.66, -0.6), (0.66, 0.05), (0, 0.66), (-0.66, 0.05)]
    d.polygon([(k(W / 2 + px * 24), k(20 + py * 24)) for px, py in inner], fill=gemcol + (255,))
    gem(d, k, 46, H - 46, 18, gemcol)
    gem(d, k, W - 46, H - 46, 18, gemcol)
    gem(d, k, W / 2, H - 22, 13, gemcol)
    d.rounded_rectangle([k(1), k(1), k(W - 2), k(H - 2)], k(38), outline=(60, 40, 10, 255), width=k(3))
    out = im.resize((W, H), Image.LANCZOS)
    cm = Image.new("L", (W, H), 0); ImageDraw.Draw(cm).rounded_rectangle([0, 0, W - 1, H - 1], 38, fill=255)
    res = Image.new("RGBA", (W, H), (0, 0, 0, 0)); res.paste(out, (0, 0), cm)
    return res

out = os.path.join(ROOT, "Art", "Cards")
for name, (dark, light, gemc) in TYPES.items():
    p = os.path.join(out, f"card_frame_{name}.png")
    frame(name, dark, light, gemc).save(p); print(p)
