"""Masada her oyuncunun yarısına serilen, kahramana özel döşenebilir zemin desenleri (proje içi çizim).
Kullanım: python gen_hero_zones.py <Assets/Assets klasörü>
Desenler kenarlardan sarar (seamless): her şekil gerektiğinde karşı kenarda da çizilir."""
import sys, os, math, random
from PIL import Image, ImageDraw, ImageFilter

ROOT = sys.argv[1]
N = 512

def wrap_draw(fn):
    """fn(dx, dy) şekli kaydırarak çizer; 9 kopya ile kenarlar sarar."""
    for dx in (-N, 0, N):
        for dy in (-N, 0, N):
            fn(dx, dy)

def mage():
    """Mor-lacivert damask: ince açık çizgili süs motifleri, yarım kaydırmalı ızgara."""
    im = Image.new("RGB", (N, N), (46, 34, 104)); d = ImageDraw.Draw(im)
    # Hafif köşegen dokulu zemin çizgileri
    for i in range(-N, 2 * N, 8):
        d.line([(i, 0), (i + N, N)], fill=(50, 38, 112), width=1)
    line = (118, 100, 210)
    fill = (64, 48, 136)
    def motif(cx, cy):
        def f(dx, dy):
            x, y = cx + dx, cy + dy
            if x < -90 or x > N + 90 or y < -90 or y > N + 90: return
            # Damask: sivri uçlu orta yaprak, iki yanda ayna kıvrımlar, üstte tomurcuk
            leaf = []
            for i in range(25):
                t = i / 24; yy = -40 + 80 * t
                w = 18 * math.sin(math.pi * t) ** 0.8
                leaf.append((x + w, y + yy))
            leaf += [(2 * x - px, py) for px, py in reversed(leaf)]
            d.polygon(leaf, fill=fill, outline=line)
            d.line([(x, y - 30), (x, y + 30)], fill=line, width=1)
            for sgn in (-1, 1):
                d.arc([x + sgn * 22 - 16, y - 8, x + sgn * 22 + 16, y + 24], 200 if sgn < 0 else -20, 340 if sgn < 0 else 160, fill=line, width=2)
                d.arc([x + sgn * 30 - 10, y - 30, x + sgn * 30 + 10, y - 10], 0, 360, fill=line, width=2)
                d.polygon([(x + sgn * 14, y + 34), (x + sgn * 34, y + 44), (x + sgn * 16, y + 48)], outline=line)
            d.ellipse([x - 6, y - 54, x + 6, y - 42], outline=line, width=2)
        wrap_draw(f)
    step = N // 4
    for gy in range(4):
        for gx in range(4):
            motif(gx * step + (step // 2 if gy % 2 else 0), gy * step + step // 2)
    return im

def raider():
    """Adalet Şövalyesi: koyu kırmızı harç arasında kızgın taşlar, turuncu parıltılar."""
    rnd = random.Random(7)
    im = Image.new("RGB", (N, N), (92, 18, 14)); d = ImageDraw.Draw(im)
    cells = []
    G = 5
    for gy in range(G):
        for gx in range(G):
            cx = gx * N / G + N / (2 * G) + rnd.uniform(-10, 10) + (N / (2 * G) if gy % 2 else 0)
            cy = gy * N / G + N / (2 * G) + rnd.uniform(-8, 8)
            cells.append((cx % N, cy, rnd.uniform(40, 48), rnd.uniform(36, 44), rnd.random()))
    for cx, cy, rx, ry, k in cells:
        pts = []
        for i in range(9):
            a = 2 * math.pi * i / 9
            r = 1 + rnd.uniform(-0.18, 0.12)
            pts.append((math.cos(a) * rx * r, math.sin(a) * ry * r))
        base = (150, 34, 24) if k > 0.5 else (112, 24, 20)
        dark = (70, 12, 12)
        def f(dx, dy, pts=pts, cx=cx, cy=cy, base=base, k=k):
            P = [(cx + dx + x, cy + dy + y) for x, y in pts]
            d.polygon([(x + 3, y + 4) for x, y in P], fill=dark)  # gölge
            d.polygon(P, fill=base, outline=(48, 8, 8))
            # Üst kenarda turuncu kızgın parıltı
            top = sorted(P, key=lambda p: p[1])[:4]
            top.sort(key=lambda p: p[0])
            d.line(top, fill=(240, 140, 40) if k > 0.3 else (200, 80, 30), width=5)
            if k > 0.6:
                d.ellipse([cx + dx - 6, cy + dy + 2, cx + dx + 2, cy + dy + 9], fill=(200, 80, 50))
                d.ellipse([cx + dx + 4, cy + dy + 4, cx + dx + 11, cy + dy + 10], fill=(200, 80, 50))
        wrap_draw(f)
    return im

def merchant():
    """Çöl Tüccarı: kum rengi zeminde dalgalı kum izleri ve seyrek küçük taneler."""
    rnd = random.Random(3)
    im = Image.new("RGB", (N, N), (196, 156, 96)); d = ImageDraw.Draw(im)
    # Kum dalgaları: periyodu döşemeye tam bölünen sinüs çizgileri
    for row in range(16):
        y0 = row * N / 16
        pts_dark, pts_light = [], []
        for x in range(0, N + 1, 4):
            y = y0 + 7 * math.sin(2 * math.pi * x / N * 2 + row * 0.9) + 3 * math.sin(2 * math.pi * x / N * 5)
            pts_dark.append((x, y)); pts_light.append((x, y - 3))
        for dy in (-N, 0, N):
            d.line([(x, y + dy) for x, y in pts_light], fill=(222, 186, 124), width=2)
            d.line([(x, y + dy) for x, y in pts_dark], fill=(160, 118, 66), width=2)
    for _ in range(900):
        x, y = rnd.randrange(N), rnd.randrange(N)
        c = rnd.choice([(170, 130, 78), (214, 178, 118), (150, 112, 64)])
        d.point((x, y), fill=c)
    return im.filter(ImageFilter.SMOOTH)

out = os.path.join(ROOT, "Art", "Board")
for name, im in (("zone_buyucu", mage()), ("zone_kizil_akinci", raider()), ("zone_col_tuccari", merchant())):
    p = os.path.join(out, name + ".png"); im.save(p); print(p)
