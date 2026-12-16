"""Kahramana özel zar atlasları (3x2, her yüz 512px). Kullanım: python gen_hero_dice.py <Assets/Assets klasörü>
Her yüzde sayı (seriler için) ve sayının sembolü; hangi sayının hangi sembol olduğu kahramanın dizilimine bağlı."""
import sys, os
from PIL import Image, ImageDraw, ImageFont

ROOT = sys.argv[1]
FB = "C:/Windows/Fonts/arialbd.ttf"

def sword(d, cx, cy, r, col):
    d.polygon([(cx, cy - r), (cx + r*.18, cy + r*.35), (cx - r*.18, cy + r*.35)], fill=col)
    d.rectangle([cx - r*.5, cy + r*.35, cx + r*.5, cy + r*.5], fill=col)
    d.rectangle([cx - r*.1, cy + r*.5, cx + r*.1, cy + r], fill=col)

def heart(d, cx, cy, r, col):
    d.ellipse([cx - r*.9, cy - r*.7, cx, cy + r*.1], fill=col)
    d.ellipse([cx, cy - r*.7, cx + r*.9, cy + r*.1], fill=col)
    d.polygon([(cx - r*.88, cy - r*.2), (cx + r*.88, cy - r*.2), (cx, cy + r*.9)], fill=col)

def bolt(d, cx, cy, r, col):
    d.polygon([(cx + r*.2, cy - r), (cx - r*.6, cy + r*.1), (cx - r*.05, cy + r*.1),
               (cx - r*.25, cy + r), (cx + r*.6, cy - r*.15), (cx + r*.05, cy - r*.15)], fill=col)

def flame(d, cx, cy, r, col):
    d.polygon([(cx, cy - r), (cx + r*.55, cy - r*.1), (cx + r*.6, cy + r*.45), (cx, cy + r*.9),
               (cx - r*.6, cy + r*.45), (cx - r*.55, cy - r*.1), (cx - r*.15, cy - r*.45)], fill=col)
    d.ellipse([cx - r*.3, cy + r*.1, cx + r*.3, cy + r*.75], fill=(255, 220, 120, 255))

def circle(d, cx, cy, r, col):
    # Büyü çemberi: iki halka ve dört nokta.
    R = r * .85
    d.ellipse([cx - R, cy - R, cx + R, cy + R], outline=col, width=int(r*.12))
    d.ellipse([cx - R*.5, cy - R*.5, cx + R*.5, cy + R*.5], outline=col, width=int(r*.1))
    for dx, dy in ((0, -1), (1, 0), (0, 1), (-1, 0)):
        px, py = cx + dx * R*.75, cy + dy * R*.75
        d.ellipse([px - r*.1, py - r*.1, px + r*.1, py + r*.1], fill=col)

def shield(d, cx, cy, r, col):
    d.polygon([(cx - r*.75, cy - r*.8), (cx + r*.75, cy - r*.8), (cx + r*.7, cy + r*.1),
               (cx, cy + r), (cx - r*.7, cy + r*.1)], fill=col)

def magic_shield(d, cx, cy, r, col):
    # Mor büyü kalkanı: kalkan, içinde açık renkli bir rün halkası.
    shield(d, cx, cy, r, col)
    d.ellipse([cx - r*.32, cy - r*.42, cx + r*.32, cy + r*.22], outline=(225, 200, 255, 255), width=int(r*.09))
    d.ellipse([cx - r*.08, cy - r*.18, cx + r*.08, cy - r*.02], fill=(225, 200, 255, 255))

def book(d, cx, cy, r, col):
    d.polygon([(cx - r, cy - r*.6), (cx, cy - r*.4), (cx, cy + r*.8), (cx - r, cy + r*.6)], fill=col)
    d.polygon([(cx + r, cy - r*.6), (cx, cy - r*.4), (cx, cy + r*.8), (cx + r, cy + r*.6)], fill=col)
    d.line([(cx, cy - r*.4), (cx, cy + r*.8)], fill=(250, 246, 236, 255), width=int(r*.08))

def coin(d, cx, cy, r, col):
    d.ellipse([cx - r*.8, cy - r*.8, cx + r*.8, cy + r*.8], fill=col)
    d.ellipse([cx - r*.55, cy - r*.55, cx + r*.55, cy + r*.55], outline=(255, 235, 150, 255), width=int(r*.08))

def drop(d, cx, cy, r, col):
    # Vaha: su damlası.
    d.ellipse([cx - r*.6, cy - r*.1, cx + r*.6, cy + r*.9], fill=col)
    d.polygon([(cx, cy - r), (cx + r*.55, cy + r*.25), (cx - r*.55, cy + r*.25)], fill=col)

def camel(d, cx, cy, r, col):
    d.ellipse([cx - r*.7, cy - r*.2, cx + r*.5, cy + r*.35], fill=col)          # gövde
    d.ellipse([cx - r*.45, cy - r*.55, cx + r*.05, cy + r*.05], fill=col)       # hörgüç
    d.polygon([(cx + r*.35, cy), (cx + r*.6, cy - r*.6), (cx + r*.75, cy - r*.55), (cx + r*.5, cy + r*.1)], fill=col)  # boyun
    d.ellipse([cx + r*.55, cy - r*.75, cx + r*.95, cy - r*.5], fill=col)        # baş
    for x in (-.55, -.3, .15, .38):
        d.rectangle([cx + r*x, cy + r*.25, cx + r*(x + .1), cy + r*.9], fill=col)  # bacaklar

# kahraman id → (dizilim, sembol çizimleri ve renkleri: a, b, c, d)
HEROES = {
    "kizil_akinci": ("aaabbc", [(sword, (200, 60, 60)), (heart, (220, 80, 120)), (bolt, (240, 170, 30))]),
    "col_tuccari": ("aabccd", [(sword, (110, 110, 125)), (coin, (225, 170, 30)), (drop, (40, 140, 210)), (camel, (170, 115, 60))]),
    "bataklik_cadisi": ("aabbcd", [(flame, (225, 90, 30)), (circle, (30, 140, 140)), (magic_shield, (120, 60, 190)), (book, (110, 75, 45))]),
}

for hero, (layout, syms) in HEROES.items():
    atlas = Image.new("RGBA", (1536, 1024), (245, 240, 230, 255)); d = ImageDraw.Draw(atlas)
    for i in range(6):
        v = i + 1
        draw, col = syms[ord(layout[i]) - ord("a")]
        x, y = (i % 3) * 512, (i // 3) * 512
        d.rounded_rectangle([x + 16, y + 16, x + 496, y + 496], 60, fill=(250, 246, 236), outline=(180, 170, 150), width=8)
        draw(d, x + 256, y + 290, 140, col + (255,))
        d.text((x + 256, y + 100), str(v), font=ImageFont.truetype(FB, 120), fill=(60, 50, 45), anchor="mm")
    path = os.path.join(ROOT, "Art", "Dice", f"dice_atlas_{hero}.png")
    atlas.save(path); print(path)
