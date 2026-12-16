"""Ekran düğmesi ikonları (proje içi üretim): tam ekran (dört ok) ve ses açık / kapalı.
Kullanım: python gen_ui_icons.py <Assets/Assets klasörü>"""
import sys, os, math
from PIL import Image, ImageDraw

ROOT = sys.argv[1]
S = 256
GOLD = (225, 180, 70, 255)
BLUE = (70, 150, 230, 255)

def arrow(d, cx, cy, ang, col):
    # Merkezden dışa doğru kalın bir ok.
    ux, uy = math.cos(ang), math.sin(ang)
    px, py = -uy, ux
    a = (cx + ux * 30, cy + uy * 30); b = (cx + ux * 82, cy + uy * 82)
    d.line([a, b], fill=col, width=22)
    tip = (cx + ux * 112, cy + uy * 112)
    d.polygon([tip, (b[0] + px * 30, b[1] + py * 30), (b[0] - px * 30, b[1] - py * 30)], fill=col)

def fullscreen():
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    for k in range(4): arrow(d, S / 2, S / 2, math.radians(45 + 90 * k), GOLD)
    return im

def speaker(d, col):
    d.rounded_rectangle([60, 104, 100, 152], 8, fill=col)
    d.polygon([(96, 108), (140, 72), (140, 184), (96, 148)], fill=col)

def sound(on):
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.ellipse([10, 10, S - 10, S - 10], outline=BLUE, width=14)
    speaker(d, BLUE)
    if on:
        d.arc([110, 88, 180, 168], -50, 50, fill=BLUE, width=12)
        d.arc([110, 64, 210, 192], -50, 50, fill=BLUE, width=12)
    else:
        d.line([(160, 96), (210, 160)], fill=BLUE, width=14)
        d.line([(210, 96), (160, 160)], fill=BLUE, width=14)
    return im

out = os.path.join(ROOT, "Art", "Icons")
for name, im in (("icon_fullscreen", fullscreen()), ("icon_sound_on", sound(True)), ("icon_sound_off", sound(False))):
    p = os.path.join(out, name + ".png"); im.save(p); print(p)
