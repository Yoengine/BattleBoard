"""Yer tutucu (placeholder) görselleri üretir. Kullanım: python gen_placeholders.py <Assets/Assets klasörü>"""
import sys, os, math, random
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = sys.argv[1]
ART = os.path.join(ROOT, "Art")
FB = "C:/Windows/Fonts/arialbd.ttf"
FR = "C:/Windows/Fonts/arial.ttf"
def font(sz, bold=True): return ImageFont.truetype(FB if bold else FR, sz)
def save(img, *p):
    path = os.path.join(ART, *p); os.makedirs(os.path.dirname(path), exist_ok=True); img.save(path); print(path)

GOLD = (212, 175, 55); DARK = (28, 24, 36); PARCH = (235, 222, 190)

# ---------- Semboller (zar yüzü / ikon) ----------
def draw_symbol(d, kind, cx, cy, r, col, bg=(0, 0, 0, 0)):
    if kind == "sword":
        d.polygon([(cx, cy - r), (cx + r*.18, cy + r*.35), (cx - r*.18, cy + r*.35)], fill=col)
        d.rectangle([cx - r*.5, cy + r*.35, cx + r*.5, cy + r*.5], fill=col)
        d.rectangle([cx - r*.1, cy + r*.5, cx + r*.1, cy + r], fill=col)
    elif kind == "shield":
        d.polygon([(cx - r*.8, cy - r*.8), (cx + r*.8, cy - r*.8), (cx + r*.8, cy), (cx, cy + r), (cx - r*.8, cy)], fill=col)
    elif kind == "heart":
        d.ellipse([cx - r*.9, cy - r*.7, cx, cy + r*.1], fill=col)
        d.ellipse([cx, cy - r*.7, cx + r*.9, cy + r*.1], fill=col)
        d.polygon([(cx - r*.88, cy - r*.2), (cx + r*.88, cy - r*.2), (cx, cy + r*.9)], fill=col)
    elif kind == "star":
        pts = []
        for i in range(10):
            a = -math.pi/2 + i*math.pi/5; rr = r if i % 2 == 0 else r*.42
            pts.append((cx + rr*math.cos(a), cy + rr*math.sin(a)))
        d.polygon(pts, fill=col)
    elif kind == "bolt":
        d.polygon([(cx + r*.2, cy - r), (cx - r*.6, cy + r*.1), (cx - r*.05, cy + r*.1),
                   (cx - r*.25, cy + r), (cx + r*.6, cy - r*.15), (cx + r*.05, cy - r*.15)], fill=col)
    elif kind == "skull":
        d.ellipse([cx - r*.8, cy - r*.9, cx + r*.8, cy + r*.5], fill=col)
        d.rectangle([cx - r*.45, cy + r*.2, cx + r*.45, cy + r*.85], fill=col)

        d.ellipse([cx - r*.55, cy - r*.35, cx - r*.1, cy + r*.1], fill=bg)
        d.ellipse([cx + r*.1, cy - r*.35, cx + r*.55, cy + r*.1], fill=bg)
    elif kind == "drop":  # zehir
        d.ellipse([cx - r*.65, cy - r*.1, cx + r*.65, cy + r*.95], fill=col)
        d.polygon([(cx, cy - r), (cx - r*.6, cy + r*.3), (cx + r*.6, cy + r*.3)], fill=col)
    elif kind == "spiral":  # sersemletme
        for i in range(3):
            rr = r*(1 - i*.3); d.arc([cx - rr, cy - rr, cx + rr, cy + rr], 20 + i*60, 320 + i*60, fill=col, width=max(4, int(r*.14)))
    elif kind == "gem":  # enerji
        d.polygon([(cx, cy - r), (cx + r*.8, cy - r*.2), (cx, cy + r), (cx - r*.8, cy - r*.2)], fill=col)

SYMBOLS = [("sword", (200, 60, 60)), ("shield", (70, 120, 200)), ("heart", (220, 80, 120)),
           ("star", GOLD), ("bolt", (240, 200, 40)), ("skull", (120, 120, 130))]

for kind, col in SYMBOLS + [("drop", (90, 180, 70)), ("spiral", (170, 110, 220)), ("gem", (60, 200, 220))]:
    img = Image.new("RGBA", (256, 256), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    draw_symbol(d, kind, 128, 128, 100, col + (255,)); save(img, "Icons", f"icon_{kind}.png")

# Zar atlası: 3x2 ızgara, her yüz 512px (Unity küpüne doku olarak). Yüz sırası = SYMBOLS sırası (1..6)
atlas = Image.new("RGBA", (1536, 1024), (245, 240, 230, 255)); d = ImageDraw.Draw(atlas)
for i, (kind, col) in enumerate(SYMBOLS):
    x, y = (i % 3)*512, (i // 3)*512
    d.rounded_rectangle([x + 16, y + 16, x + 496, y + 496], 60, fill=(250, 246, 236), outline=(180, 170, 150), width=8)
    draw_symbol(d, kind, x + 256, y + 236, 150, col + (255,), (250, 246, 236, 255))
    d.text((x + 256, y + 440), str(i + 1), font=font(56), fill=(90, 80, 70), anchor="mm")
save(atlas, "Dice", "dice_face_atlas.png")

# ---------- Kart arkası ----------
W, H = 750, 1050
back = Image.new("RGBA", (W, H), DARK); d = ImageDraw.Draw(back)
for i in range(-H, W, 40):
    d.line([(i, 0), (i + H, H)], fill=(40, 34, 52), width=14)
d.rounded_rectangle([20, 20, W - 20, H - 20], 40, outline=GOLD, width=10)
d.rounded_rectangle([50, 50, W - 50, H - 50], 28, outline=(140, 115, 40), width=4)
cx, cy = W//2, H//2
d.ellipse([cx - 170, cy - 170, cx + 170, cy + 170], fill=DARK, outline=GOLD, width=10)
draw_symbol(d, "star", cx, cy, 120, GOLD + (255,))
d.text((cx, H - 110), "PLACEHOLDER", font=font(36), fill=(140, 115, 40), anchor="mm")
save(back, "Cards", "card_back.png")

# ---------- Kart ön çerçeveleri (şeffaf görsel penceresi) ----------
# Düzen (px): isim 40-130, görsel penceresi 60,150 - 690,600, tip şeridi 610-660, açıklama 675-990
FRAMES = {"attack": (170, 50, 50), "defense": (50, 90, 170), "utility": (60, 140, 80), "upgrade": (150, 90, 170), "white": (222, 222, 230)}
for name, col in FRAMES.items():
    f = Image.new("RGBA", (W, H), col + (255,)); d = ImageDraw.Draw(f)
    d.rounded_rectangle([0, 0, W - 1, H - 1], 40, outline=GOLD, width=14)
    d.rounded_rectangle([60, 40, 690, 130], 20, fill=PARCH, outline=GOLD, width=5)          # isim
    d.rounded_rectangle([60, 675, 690, 990], 20, fill=PARCH, outline=GOLD, width=5)         # açıklama
    d.rounded_rectangle([140, 612, 610, 662], 16, fill=DARK, outline=GOLD, width=4)         # tip şeridi
    d.text((W//2, 637), name.upper(), font=font(30), fill=GOLD, anchor="mm")
    d.rectangle([60, 150, 690, 600], fill=(0, 0, 0, 0))                                      # görsel penceresi
    d.rectangle([60, 150, 690, 600], outline=GOLD, width=6)
    d.ellipse([10, 10, 120, 120], fill=DARK, outline=GOLD, width=6)                          # maliyet
    draw_symbol(d, "gem", 65, 65, 34, (60, 200, 220, 160))
    # örnek yazılar yok; Unity'de TextMeshPro ile yazılacak
    save(f, "Cards", f"card_frame_{name}.png")

# Düzen kılavuzu (sadece referans, oyunda kullanılmaz)
g = Image.open(os.path.join(ART, "Cards", "card_frame_attack.png")).copy(); d = ImageDraw.Draw(g)
d.rectangle([60, 150, 690, 600], fill=(80, 80, 80, 255))
for (x0, y0, x1, y1), t in [((60, 40, 690, 130), "KART ADI"), ((60, 150, 690, 600), "GÖRSEL 630x450"),
                            ((60, 675, 690, 990), "ETKİ METNİ"), ((10, 10, 120, 120), "")]:
    if t: d.text(((x0 + x1)//2, (y0 + y1)//2), t, font=font(40), fill=(30, 30, 30) if "GÖRSEL" not in t else (230, 230, 230), anchor="mm")
d.text((65, 65), "2", font=font(56), fill=(255, 255, 255), anchor="mm")
save(g, "Cards", "card_layout_guide.png")

# ---------- Oyuncu paneli ----------
BW, BH = 2048, 1024
b = Image.new("RGBA", (BW, BH), (46, 38, 58, 255)); d = ImageDraw.Draw(b)
d.rounded_rectangle([8, 8, BW - 8, BH - 8], 40, outline=GOLD, width=12)
# Portre
d.rounded_rectangle([40, 40, 440, 540], 24, fill=(30, 26, 40), outline=GOLD, width=6)
d.text((240, 290), "KAHRAMAN\nPORTRESİ", font=font(40), fill=(120, 110, 140), anchor="mm", align="center")
# Can / enerji
for i, (lab, kind, col) in enumerate([("CAN", "heart", (220, 80, 120)), ("ENERJİ", "gem", (60, 200, 220))]):
    y = 570 + i*200
    d.rounded_rectangle([40, y, 440, y + 170], 24, fill=(30, 26, 40), outline=col, width=6)
    draw_symbol(d, kind, 120, y + 85, 55, col + (255,))
    d.text((300, y + 50), lab, font=font(36), fill=col, anchor="mm")
    d.text((300, y + 115), "00", font=font(70), fill=(240, 240, 240), anchor="mm")
# Yetenek slotları 2x3
for i in range(6):
    x = 480 + (i % 3)*400; y = 40 + (i // 3)*330
    d.rounded_rectangle([x, y, x + 380, y + 310], 20, fill=PARCH, outline=GOLD, width=6)
    d.rectangle([x + 20, y + 20, x + 360, y + 80], fill=(210, 195, 160))
    d.text((x + 190, y + 50), f"YETENEK {i + 1}", font=font(30), fill=(70, 55, 40), anchor="mm")
    for k in range(5):
        d.rounded_rectangle([x + 30 + k*66, y + 100, x + 86 + k*66, y + 156], 10, outline=(150, 135, 110), width=4)
    d.text((x + 190, y + 235), "etki metni", font=font(28, False), fill=(110, 95, 75), anchor="mm")
# Durum efektleri
d.rounded_rectangle([480, 720, 1660, 980], 20, fill=(30, 26, 40), outline=GOLD, width=6)
d.text((1070, 750), "DURUM EFEKTLERİ", font=font(30), fill=GOLD, anchor="mm")
for k, (kind, col) in enumerate([("drop", (90, 180, 70)), ("spiral", (170, 110, 220)), ("shield", (70, 120, 200)), (None, None), (None, None), (None, None)]):
    x = 540 + k*185
    d.ellipse([x, 800, x + 150, 950], outline=(120, 110, 140), width=5)
    if kind: draw_symbol(d, kind, x + 75, 875, 50, col + (255,))
# Deste / atılanlar
for i, lab in enumerate(["DESTE", "ATILAN"]):
    x = 1700 + 0; y = 40 + i*470
    d.rounded_rectangle([1700, y, 2008, y + 430], 20, outline=GOLD, width=6)
    d.text((1854, y + 215), lab, font=font(36), fill=(150, 140, 170), anchor="mm")
save(b, "Board", "player_board.png")

# ---------- Masa dokusu (döşenebilir keçe) ----------
random.seed(7); T = 1024
felt = Image.new("RGB", (T, T), (34, 78, 52)); px = felt.load()
for y in range(T):
    for x in range(T):
        n = random.randint(-10, 10); r, g_, bb = 34 + n, 78 + n, 52 + n
        px[x, y] = (r, g_, bb)
felt = felt.filter(ImageFilter.GaussianBlur(0.8))
save(felt, "Board", "table_felt.png")
# Ahşap kenar şeridi
wood = Image.new("RGB", (1024, 256)); d = ImageDraw.Draw(wood)
for y in range(256):
    v = int(20*math.sin(y*.15) + 10*math.sin(y*.43))
    d.line([(0, y), (1024, y)], fill=(110 + v, 70 + v//2, 40 + v//3))
save(wood, "Board", "table_wood_edge.png")
