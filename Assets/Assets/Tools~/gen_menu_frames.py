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

def frame(size, inset, cut, lw, inner_inset, inner_lw, fill, corner_r, inner_col, outer_col=GOLD, corner_col=GOLD):
    W, H = size
    im = Image.new("RGBA", (W * SS, H * SS), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    k = lambda v: v * SS
    outer = [(k(x), k(y)) for x, y in cut_rect(d, inset, inset, W - 1 - inset, H - 1 - inset, cut)]
    d.polygon(outer, fill=fill)
    d.line(outer + [outer[0]], fill=outer_col, width=k(lw), joint="curve")
    ii = inner_inset
    d.rectangle([k(ii), k(ii), k(W - 1 - ii), k(H - 1 - ii)], outline=inner_col, width=max(1, int(k(inner_lw))))
    if corner_r:
        for cx, cy in ((ii, ii), (W - 1 - ii, ii), (ii, H - 1 - ii), (W - 1 - ii, H - 1 - ii)):
            d.polygon([(k(x), k(y)) for x, y in diamond(cx, cy, corner_r)], fill=corner_col)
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

# Oyun içi paneller: sıcak koyu altın-kahve dolgu, metalik altın çerçeve, köşelerde art deco kıvrımlar,
# üst/alt ortada gümüş elmas taş (ayrı görsel).
WARM = (58, 46, 24, 246)
WARM_EDGE = (34, 26, 12, 246)
WARM_BTN = (70, 54, 26, 250)
SILVER = (214, 216, 224, 255)

def gold_fill(size):
    """Köşegen, yumuşak metalik altın degrade (iki parlak bant)."""
    W, H = size
    stops = [(0.0, (236, 200, 112)), (0.25, (184, 136, 48)), (0.5, (246, 214, 128)), (0.75, (170, 122, 40)), (1.0, (232, 194, 104))]
    def col(t):
        for i in range(len(stops) - 1):
            if stops[i][0] <= t <= stops[i + 1][0]:
                u = (t - stops[i][0]) / (stops[i + 1][0] - stops[i][0])
                return tuple(int(stops[i][1][k] + (stops[i + 1][1][k] - stops[i][1][k]) * u) for k in range(3)) + (255,)
        return stops[-1][1] + (255,)
    # 1 piksel yüksekliğinde şerit üretip köşegen için kaydırarak döşe
    span = W + H
    lut = [col(i / (span - 1)) for i in range(span)]
    g = Image.new("RGBA", size); px = g.load()
    for y in range(H):
        for x in range(W):
            px[x, y] = lut[x + y]
    return g

def metal(im, mask):
    """Maskeyi metalik altınla boyar."""
    im.paste(gold_fill(im.size), (0, 0), mask)

def edge_fill(d, W, H, inset, k):
    """Kenarlara doğru koyulaşan dolgu (9 dilim güvenli: her kenar boyunca aynı)."""
    steps = 14
    for i in range(steps):
        t = i / (steps - 1)
        c = tuple(int(WARM_EDGE[j] + (WARM[j] - WARM_EDGE[j]) * t) for j in range(4))
        o = inset + i * 2
        d.rectangle([k(o), k(o), k(W - 1 - o), k(H - 1 - o)], fill=c)

def corner_scroll(md, k, x, y, sx, sy, L):
    """Köşe süsü: iki kenar boyunca incelen sivri kollar, köşede kıvrım ve küçük elmas."""
    for (ax, ay) in ((1, 0), (0, 1)):
        bx, by = ay, ax  # kola dik yön
        p0 = (x, y)
        tip = (x + sx * ax * L, y + sy * ay * L)
        w = 7
        md.polygon([(k(p0[0] + sx * bx * w), k(p0[1] + sy * by * w)), (k(tip[0]), k(tip[1])), (k(p0[0]), k(p0[1]))], fill=255)
        # ikinci, daha kısa iç kol
        tip2 = (x + sx * (ax * L * 0.55 + bx * 9), y + sy * (ay * L * 0.55 + by * 9))
        md.polygon([(k(x + sx * bx * 9), k(y + sy * by * 9)), (k(tip2[0]), k(tip2[1])), (k(x + sx * (bx * 13 + ax * 6)), k(y + sy * (by * 13 + ay * 6)))], fill=255)
    cx, cy = x + sx * 18, y + sy * 18
    md.arc([k(cx - 12), k(cy - 12), k(cx + 12), k(cy + 12)], 0, 360, fill=255, width=k(3))
    md.polygon([(k(px), k(py)) for px, py in diamond(cx, cy, 6)], fill=255)

def game_frame(size, border_w, inset, inner_inset, scroll_len, fill_inset=4, btn=False):
    W, H = size
    im = Image.new("RGBA", (W * SS, H * SS), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    k = lambda v: int(v * SS)
    if btn:
        d.rounded_rectangle([k(inset), k(inset), k(W - 1 - inset), k(H - 1 - inset)], k(6), fill=WARM_BTN)
    else:
        edge_fill(d, W, H, fill_inset, k)
    mask = Image.new("L", im.size, 0); md = ImageDraw.Draw(mask)
    # dış metalik çerçeve
    md.rounded_rectangle([k(inset), k(inset), k(W - 1 - inset), k(H - 1 - inset)], k(6), outline=255, width=k(border_w))
    # ince iç çizgi
    md.rectangle([k(inner_inset), k(inner_inset), k(W - 1 - inner_inset), k(H - 1 - inner_inset)], outline=255, width=k(1.6))
    if scroll_len:
        for (x, y, sx, sy) in ((inner_inset, inner_inset, 1, 1), (W - 1 - inner_inset, inner_inset, -1, 1),
                               (inner_inset, H - 1 - inner_inset, 1, -1), (W - 1 - inner_inset, H - 1 - inner_inset, -1, -1)):
            corner_scroll(md, k, x, y, sx, sy, scroll_len)
    metal(im, mask)
    # gümüş ince dış hat
    d2 = ImageDraw.Draw(im)
    d2.rounded_rectangle([k(inset - 2), k(inset - 2), k(W + 1 - inset), k(H + 1 - inset)], k(7), outline=SILVER, width=k(1.4))
    return im.resize((W, H), Image.LANCZOS)

def gem():
    """Gümüş elmas taş: dört yüzlü, farklı tonlar."""
    S = 64
    im = Image.new("RGBA", (S * SS, S * SS), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    k = lambda v: int(v * SS)
    c = S / 2; r = 28
    top, right, bot, left = (c, c - r), (c + r, c), (c, c + r), (c - r, c)
    mid = (c, c)
    shades = [(244, 246, 252), (170, 176, 190), (120, 126, 140), (205, 210, 222)]
    for (a, b), col in zip(((left, top), (top, right), (right, bot), (bot, left)), shades):
        d.polygon([(k(x), k(y)) for x, y in (a, b, mid)], fill=col)
    # iç tabla
    d.polygon([(k(x), k(y)) for x, y in diamond(c, c, 11)], fill=(230, 234, 244), outline=(150, 156, 170))
    d.polygon([(k(x), k(y)) for x, y in diamond(c, c, r)], outline=(90, 94, 106), width=k(2))
    return im.resize((S, S), Image.LANCZOS)

def banner():
    """Üst durum şeridi: iki ucu sivri (altıgen), art deco basamaklı çizgiler. Yatayda 9 dilimli (uçlar sabit)."""
    W, H, cap = 480, 184, 100
    im = Image.new("RGBA", (W * SS, H * SS), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    k = lambda v: int(v * SS)
    def shape(inset):
        t, b, m = 14 + inset, H - 15 - inset, H / 2
        tipL, tipR = 6 + inset * 1.4, W - 7 - inset * 1.4
        return [(cap - 6, t), (W - cap + 6, t), (tipR, m), (W - cap + 6, b), (cap - 6, b), (tipL, m)]
    d.polygon([(k(x), k(y)) for x, y in shape(0)], fill=WARM)
    d.polygon([(k(x), k(y)) for x, y in shape(10)], fill=(66, 52, 26, 246))
    mask = Image.new("L", im.size, 0); md = ImageDraw.Draw(mask)
    o = [(k(x), k(y)) for x, y in shape(0)]
    md.line(o + [o[0]], fill=255, width=k(6), joint="curve")
    i2 = [(k(x), k(y)) for x, y in shape(14)]
    md.line(i2 + [i2[0]], fill=255, width=k(2), joint="curve")
    # uçlarda iç içe elmaslar ve basamaklı yatay çizgiler (art deco)
    for x, sgn in ((34, 1), (W - 35, -1)):
        md.polygon([(k(px), k(py)) for px, py in diamond(x, H / 2, 16)], outline=255, width=k(2))
        md.polygon([(k(px), k(py)) for px, py in diamond(x, H / 2, 7)], fill=255)
        for j, yy in enumerate((H / 2 - 30, H / 2 + 30)):
            x0 = x + sgn * 22
            md.line([(k(x0), k(yy)), (k(x0 + sgn * 30), k(yy)), (k(x0 + sgn * 40), k(yy + (-8 if j == 0 else 8))), (k(x0 + sgn * 70), k(yy + (-8 if j == 0 else 8)))], fill=255, width=k(2))
    # orta kısımda üst ve alt çift çizgi (yatay uzar)
    for yy in (26, H - 27):
        md.line([(k(cap - 6), k(yy)), (k(W - cap + 6), k(yy))], fill=255, width=k(1.2))
    metal(im, mask)
    o2 = [(k(x), k(y)) for x, y in shape(-3)]
    d.line(o2 + [o2[0]], fill=SILVER, width=k(1.6), joint="curve")
    return im.resize((W, H), Image.LANCZOS)

out = os.path.join(ROOT, "Art", "UI")
os.makedirs(out, exist_ok=True)
items = {
    "menu_panel": frame((256, 256), 6, 26, 3, 20, 2, NAVY, 7, GOLD_SOFT),
    "menu_button": frame((160, 96), 4, 14, 3, 12, 1.5, NAVY_BTN, 0, GOLD_SOFT),
    "menu_ornament": ornament(),
    "menu_tip": tip(),
    "game_panel": game_frame((256, 256), 7, 8, 22, 56),
    "game_button": game_frame((160, 96), 5, 5, 13, 0, btn=True),
    "game_banner": banner(),
    "game_gem": gem(),
}
for name, im in items.items():
    p = os.path.join(out, name + ".png"); im.save(p); print(p)
