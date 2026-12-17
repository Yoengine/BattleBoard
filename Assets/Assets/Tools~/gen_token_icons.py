"""Kahraman tokenlerinin ikonları (proje içinde çizildi): Koruma, Ateş, Büyü Çemberi, Kervan, Su, Kasırga.
Kullanım: python gen_token_icons.py <Assets/Assets klasörü>"""
import sys, os, math
from PIL import Image, ImageDraw, ImageFilter

ROOT = sys.argv[1]
S = 512          # çizim boyu (sonra 256'ya küçültülür)
OUT = 256

def canvas():
    return Image.new("RGBA", (S, S), (0, 0, 0, 0))

def finish(sym, glow):
    """Koyu kontur + renkli hafif parıltı ekleyip küçültür."""
    a = sym.split()[3]
    outline = Image.new("RGBA", (S, S), (20, 14, 10, 255)); outline.putalpha(a.filter(ImageFilter.MaxFilter(15)))
    halo = Image.new("RGBA", (S, S), glow + (0,)); halo.putalpha(a.filter(ImageFilter.MaxFilter(31)).filter(ImageFilter.GaussianBlur(14)).point(lambda v: v * 0.55))
    im = canvas(); im.alpha_composite(halo); im.alpha_composite(outline); im.alpha_composite(sym)
    return im.resize((OUT, OUT), Image.LANCZOS)

def shade(d, poly, base, light):
    d.polygon(poly, fill=base)

def su():
    im = canvas(); d = ImageDraw.Draw(im)
    cx, top, r = 256, 70, 140
    cy = 300
    pts = [(cx, top)]
    for i in range(0, 181):
        a = math.radians(-20 + i * (220 / 180))
        pts.append((cx + r * math.cos(a + math.pi), cy - r * math.sin(a + math.pi)))
    # damla: üst uç + alt daire
    d.polygon([(cx, top), (cx - 128, cy - 40), (cx + 128, cy - 40)], fill=(40, 120, 220, 255))
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=(40, 120, 220, 255))
    d.ellipse([cx - r + 24, cy - r + 30, cx + r - 40, cy + r - 20], fill=(70, 160, 240, 255))
    d.ellipse([cx - 80, cy - 60, cx - 30, cy + 10], fill=(210, 240, 255, 255))
    return finish(im, (80, 170, 255))

def ates():
    im = canvas(); d = ImageDraw.Draw(im)
    def flame(sc, col, dy=0):
        pts = [(256, 60), (330, 170), (380, 270), (370, 360), (320, 430), (256, 450), (192, 430), (142, 360), (132, 270), (170, 200), (210, 240), (220, 160)]
        pts = [(256 + (x - 256) * sc, 450 - (450 - y) * sc + dy) for x, y in pts]
        d.polygon(pts, fill=col)
    flame(1.0, (200, 40, 20, 255))
    flame(0.72, (245, 120, 30, 255))
    flame(0.42, (255, 220, 90, 255))
    return finish(im, (255, 110, 30))

def buyu_cemberi():
    im = canvas(); d = ImageDraw.Draw(im)
    c, R = 256, 190
    d.ellipse([c - R, c - R, c + R, c + R], outline=(150, 80, 230, 255), width=30)
    d.ellipse([c - R + 50, c - R + 50, c + R - 50, c + R - 50], outline=(190, 130, 255, 255), width=12)
    # beş köşeli yıldız (çizgilerle)
    pts = [(c + 130 * math.cos(math.radians(-90 + i * 144)), c + 130 * math.sin(math.radians(-90 + i * 144))) for i in range(6)]
    d.line(pts, fill=(220, 180, 255, 255), width=14, joint="curve")
    for i in range(8):  # rün noktaları
        a = math.radians(i * 45)
        x, y = c + (R - 2) * math.cos(a), c + (R - 2) * math.sin(a)
        d.ellipse([x - 16, y - 16, x + 16, y + 16], fill=(235, 210, 255, 255))
    return finish(im, (170, 90, 255))

def koruma():
    im = canvas(); d = ImageDraw.Draw(im)
    pts = [(256, 50), (430, 110), (420, 280), (256, 460), (92, 280), (82, 110)]
    d.polygon(pts, fill=(200, 160, 60, 255))
    inner = [(256, 90), (395, 138), (387, 274), (256, 418), (125, 274), (117, 138)]
    d.polygon(inner, fill=(60, 130, 170, 255))
    # rün: dikey çizgi ve iki ok kolu
    d.line([(256, 150), (256, 360)], fill=(220, 245, 255, 255), width=22)
    d.line([(256, 200), (190, 150)], fill=(220, 245, 255, 255), width=18)
    d.line([(256, 200), (322, 150)], fill=(220, 245, 255, 255), width=18)
    d.line([(256, 290), (200, 340)], fill=(220, 245, 255, 255), width=18)
    d.line([(256, 290), (312, 340)], fill=(220, 245, 255, 255), width=18)
    return finish(im, (120, 200, 240))

def kervan():
    im = canvas(); d = ImageDraw.Draw(im)
    col, dark = (196, 140, 72, 255), (150, 100, 48, 255)
    # gövde ve hörgüçler
    d.ellipse([130, 200, 390, 330], fill=col)
    d.ellipse([170, 140, 260, 250], fill=col)
    d.ellipse([250, 150, 340, 250], fill=col)
    # boyun ve baş
    d.polygon([(370, 240), (410, 150), (440, 150), (405, 270)], fill=col)
    d.ellipse([400, 120, 470, 175], fill=col)
    d.ellipse([440, 135, 452, 147], fill=(30, 20, 10, 255))
    # bacaklar
    for x in (160, 205, 300, 345):
        d.rectangle([x, 300, x + 24, 430], fill=dark)
    # kuyruk
    d.line([(135, 250), (100, 300)], fill=dark, width=12)
    # sırtta yük çuvalı
    d.rounded_rectangle([205, 175, 300, 225], 14, fill=(120, 60, 40, 255))
    d.line([(252, 175), (252, 225)], fill=(230, 190, 90, 255), width=8)
    return finish(im, (230, 180, 90))

def kasirga():
    im = canvas(); d = ImageDraw.Draw(im)
    # kum hortumu: yukarıdan aşağı daralan yatay elipsler, kum tonları
    cols = [(214, 176, 112), (196, 152, 88), (226, 190, 130), (180, 136, 76)]
    n = 7
    for i in range(n):
        t = i / (n - 1)
        w = 200 - 150 * t
        y = 80 + i * 55
        x = 256 + 40 * math.sin(t * 3.0)
        d.ellipse([x - w, y - 26, x + w, y + 26], outline=cols[i % 4] + (255,), width=22)
    # tabanda kum bulutu
    for dx, r in ((-60, 34), (0, 42), (60, 34), (-25, 28), (35, 26)):
        d.ellipse([256 + dx - r, 440 - r, 256 + dx + r, 440 + r * 0.7], fill=(200, 160, 100, 255))
    # savrulan kum taneleri
    for x, y in ((80, 150), (430, 210), (110, 300), (420, 330), (400, 110)):
        d.ellipse([x - 9, y - 9, x + 9, y + 9], fill=(230, 196, 140, 255))
    return finish(im, (220, 170, 90))

out = os.path.join(ROOT, "Art", "Icons")
for name, fn in (("koruma", koruma), ("ates", ates), ("buyu_cemberi", buyu_cemberi), ("kervan", kervan), ("su", su), ("kasirga", kasirga)):
    p = os.path.join(out, f"token_{name}.png"); fn().save(p); print(p)
