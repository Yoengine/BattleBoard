"""Ana menü için altın süslü lacivert çerçeveler (proje içi çizim, 9 dilimli kullanılır).
Kullanım: python gen_menu_frames.py <Assets/Assets klasörü>
Çizimler 2x çözünürlükte; Unity'de pixelsPerUnitMultiplier = 2 ile yarı boyda görünür."""
import sys, os
from PIL import Image, ImageDraw

ROOT = sys.argv[1]
GOLD = (226, 186, 96, 255)
GOLD_SOFT = (226, 186, 96, 120)
NAVY = (13, 20, 46, 246)
NAVY_BTN = (20, 30, 66, 250)
SS = 4  # kenar yumuşatma için büyük çizip küçült

def cut_rect(d, x0, y0, x1, y1, c):
    """Köşeleri kesik dikdörtgen çokgeni."""
    return [(x0 + c, y0), (x1 - c, y0), (x1, y0 + c), (x1, y1 - c), (x1 - c, y1), (x0 + c, y1), (x0, y1 - c), (x0, y0 + c)]

def diamond(cx, cy, r):
    return [(cx, cy - r), (cx + r, cy), (cx, cy + r), (cx - r, cy)]

def frame(size, inset, cut, lw, inner_inset, inner_lw, fill, corner_r, inner_col):
    W, H = size
    im = Image.new("RGBA", (W * SS, H * SS), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    k = lambda v: v * SS
    outer = [(k(x), k(y)) for x, y in cut_rect(d, inset, inset, W - 1 - inset, H - 1 - inset, cut)]
    d.polygon(outer, fill=fill)
    d.line(outer + [outer[0]], fill=GOLD, width=k(lw), joint="curve")
    ii = inner_inset
    d.rectangle([k(ii), k(ii), k(W - 1 - ii), k(H - 1 - ii)], outline=inner_col, width=max(1, int(k(inner_lw))))
    if corner_r:
        for cx, cy in ((ii, ii), (W - 1 - ii, ii), (ii, H - 1 - ii), (W - 1 - ii, H - 1 - ii)):
            d.polygon([(k(x), k(y)) for x, y in diamond(cx, cy, corner_r)], fill=GOLD)
    return im.resize((W, H), Image.LANCZOS)

def ornament():
    """Panel kenarının ortasına konan elmas süs: iki yana incelen çizgiler."""
    W, H = 240, 56
    im = Image.new("RGBA", (W * SS, H * SS), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    k = lambda v: v * SS
    cx, cy = W / 2, H / 2
    for sgn in (-1, 1):
        d.polygon([(k(cx + sgn * 22), k(cy - 3)), (k(cx + sgn * 112), k(cy)), (k(cx + sgn * 22), k(cy + 3))], fill=GOLD)
    d.polygon([(k(x), k(y)) for x, y in diamond(cx, cy, 24)], fill=NAVY, outline=GOLD, width=k(3))
    d.polygon([(k(x), k(y)) for x, y in diamond(cx, cy, 11)], fill=GOLD)
    for sgn in (-1, 1):
        d.polygon([(k(x), k(y)) for x, y in diamond(cx + sgn * 34, cy, 6)], fill=GOLD)
    return im.resize((W, H), Image.LANCZOS)

def tip():
    """Düğme uçlarındaki küçük elmas."""
    S = 40
    im = Image.new("RGBA", (S * SS, S * SS), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.polygon([(x * SS, y * SS) for x, y in diamond(S / 2, S / 2, 16)], fill=NAVY_BTN, outline=GOLD, width=3 * SS)
    d.polygon([(x * SS, y * SS) for x, y in diamond(S / 2, S / 2, 6)], fill=GOLD)
    return im.resize((S, S), Image.LANCZOS)

out = os.path.join(ROOT, "Art", "UI")
os.makedirs(out, exist_ok=True)
items = {
    "menu_panel": frame((256, 256), 6, 26, 3, 20, 2, NAVY, 7, GOLD_SOFT),
    "menu_button": frame((160, 96), 4, 14, 3, 12, 1.5, NAVY_BTN, 0, GOLD_SOFT),
    "menu_ornament": ornament(),
    "menu_tip": tip(),
}
for name, im in items.items():
    p = os.path.join(out, name + ".png"); im.save(p); print(p)
