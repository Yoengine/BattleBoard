"""Germania One'a Türkçe ğ Ğ ş Ş ekler; OFL 'Reserved Font Name' gereği yeni adla kaydeder."""
import sys
from fontTools.ttLib import TTFont
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.ttLib.tables._g_l_y_f import Glyph, GlyphComponent

src, dst = sys.argv[1], sys.argv[2]
f = TTFont(src)
glyf = f['glyf']; hmtx = f['hmtx']; cm = f.getBestCmap()

def add(name, glyph, adv, lsb=None):
    order = f.getGlyphOrder()
    if name not in order:
        order.append(name); f.setGlyphOrder(order)
    glyf[name] = glyph
    glyph.recalcBounds(glyf)
    hmtx[name] = (adv, glyph.xMin if lsb is None else lsb)

# Breve: hilal şekli (proje içi çizim)
W, H = 240, 140
pen = TTGlyphPen(None)
pen.moveTo((0, H)); pen.qCurveTo((W / 2, -H), (W, H))
pen.lineTo((W - 34, H)); pen.qCurveTo((W / 2, -50), (34, H)); pen.closePath()
add('brevecomb.tr', pen.glyph(), W + 20, 0)

def comp(name, base, mark, dx, dy):
    g = Glyph(); g.numberOfContours = -1; g.components = []
    for gn, x, y in ((base, 0, 0), (mark, dx, dy)):
        c = GlyphComponent(); c.glyphName = gn; c.x = x; c.y = y; c.flags = 0x4 if gn == base else 0
        g.components.append(c)
    add(name, g, hmtx[base][0])

def center(base, markW):
    gb = glyf[base]; return int((gb.xMin + gb.xMax) / 2 - markW / 2)

cw = glyf['cedilla']; cedW = cw.xMax - cw.xMin
comp('scedilla', cm[ord('s')], 'cedilla', center(cm[ord('s')], cedW) - cw.xMin, 0)
comp('Scedilla', cm[ord('S')], 'cedilla', center(cm[ord('S')], cedW) - cw.xMin, 0)
comp('gbreve', cm[ord('g')], 'brevecomb.tr', center(cm[ord('g')], W), 600)
comp('Gbreve', cm[ord('G')], 'brevecomb.tr', center(cm[ord('G')], W), 760)

for t in f['cmap'].tables:
    if t.isUnicode():
        t.cmap.update({0x15F: 'scedilla', 0x15E: 'Scedilla', 0x11F: 'gbreve', 0x11E: 'Gbreve'})
if 'DSIG' in f: del f['DSIG']
for rec in f['name'].names:
    s = rec.toUnicode()
    s2 = s.replace('Germania One', 'Zar Gotik').replace('GermaniaOne', 'ZarGotik')
    if s2 != s: rec.string = s2
f.save(dst); print('ok', dst)
