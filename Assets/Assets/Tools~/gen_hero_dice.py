"""Kahramana özel zar atlasları (3x2, her yüz 512px). Kullanım: python gen_hero_dice.py <Assets/Assets klasörü>
Her yüzde sayı (seriler için) ve sayının sembolü: 1-2-3 → A, 4-5 → B, 6 → C."""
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

# kahraman id → (A, B, C) sembol çizimleri ve renkleri
HEROES = {
    "kizil_akinci": [(sword, (200, 60, 60)), (heart, (220, 80, 120)), (bolt, (240, 170, 30))],
}

for hero, syms in HEROES.items():
    atlas = Image.new("RGBA", (1536, 1024), (245, 240, 230, 255)); d = ImageDraw.Draw(atlas)
    for i in range(6):
        v = i + 1
        draw, col = syms[0] if v <= 3 else syms[1] if v <= 5 else syms[2]
        x, y = (i % 3) * 512, (i // 3) * 512
        d.rounded_rectangle([x + 16, y + 16, x + 496, y + 496], 60, fill=(250, 246, 236), outline=(180, 170, 150), width=8)
        draw(d, x + 256, y + 290, 140, col + (255,))
        d.text((x + 256, y + 100), str(v), font=ImageFont.truetype(FB, 120), fill=(60, 50, 45), anchor="mm")
    path = os.path.join(ROOT, "Art", "Dice", f"dice_atlas_{hero}.png")
    atlas.save(path); print(path)
