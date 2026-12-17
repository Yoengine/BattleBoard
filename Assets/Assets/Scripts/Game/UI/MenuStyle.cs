using UnityEngine;
using UnityEngine.UI;

namespace ZarDuello.Game
{
    /// <summary>
    /// Ana menü görünümü: altın süslü lacivert çerçeveler (9 dilimli) ve gotik yazı tipi.
    /// Çerçeve görselleri Tools~/gen_menu_frames.py ile üretilir (2x çizim).
    /// </summary>
    public static class MenuStyle
    {
        public static readonly Color Gold = new Color(0.89f, 0.73f, 0.38f);
        public static readonly Color Cream = new Color(0.95f, 0.91f, 0.80f);
        public static readonly Color Backdrop = new Color(0.02f, 0.03f, 0.08f, 0.96f);
        public static readonly Color PickedTint = new Color(0.6f, 1f, 0.65f);

        private static GameAssets _assets;
        private static Sprite _panel, _button, _ornament, _tip;
        private static Sprite _gamePanel, _gameButton, _banner;

        public static Font Font => _assets != null && _assets.menuFont != null ? _assets.menuFont : Ui.Font;

        public static void Init(GameAssets assets)
        {
            _assets = assets;
            _panel = Make(assets.menuPanel, 64);
            _button = Make(assets.menuButton, 32);
            _ornament = Make(assets.menuOrnament, 0);
            _tip = Make(assets.menuTip, 0);
            _gamePanel = Make(assets.gamePanel, 80); // köşe süsleri sabit kalsın
            _gameButton = Make(assets.gameButton, 32);
            _banner = Make(assets.gameBanner, new Vector4(100, 0, 100, 0));
        }

        private static Sprite Make(Texture2D tex, Vector4 border)
        {
            if (tex == null) return null;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, border);
        }

        private static Sprite Make(Texture2D tex, float border) => Make(tex, new Vector4(border, border, border, border));

        private static void Slice(Image img, Sprite s)
        {
            if (s == null) return;
            img.sprite = s;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 2f; // çizimler 2x
            img.color = Color.white;
            var o = img.GetComponent<Outline>();
            if (o != null) Object.Destroy(o);
        }

        /// <summary>Paneli süslü çerçeveye çevirir; istenirse üst ve alt kenarın ortasına elmas süs koyar.</summary>
        public static Image Panel(Image img, bool topOrnament = true, bool bottomOrnament = false)
        {
            Slice(img, _panel);
            if (_ornament != null)
            {
                if (topOrnament) Ornament(img.transform, 1);
                if (bottomOrnament) Ornament(img.transform, 0);
            }
            return img;
        }

        private static void Ornament(Transform parent, float y)
        {
            var o = Ui.Image("Süs", parent, Color.white);
            o.sprite = _ornament;
            o.raycastTarget = false;
            o.rectTransform.Anchor(new Vector2(0.5f, y), new Vector2(0.5f, 0.5f), new Vector2(0, y > 0.5f ? -3 : 3), new Vector2(240, 56));
        }

        /// <summary>Düğmeyi çerçeveli lacivert düğmeye ve gotik yazıya çevirir; uçlara küçük elmaslar koyar.</summary>
        public static Button Button(Button b, bool tips = true)
        {
            var img = b.GetComponent<Image>();
            Slice(img, _button);
            var colors = b.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.35f, 1.3f, 1.15f);
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.75f, 0.7f, 0.6f);
            b.colors = colors;
            var label = b.GetComponentInChildren<Text>();
            if (label != null) Label(label, Gold);
            if (tips && _tip != null)
            {
                for (int side = 0; side < 2; side++)
                {
                    var t = Ui.Image("Uç", b.transform, Color.white);
                    t.sprite = _tip;
                    t.raycastTarget = false;
                    t.rectTransform.Anchor(new Vector2(side, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20, 20));
                }
            }
            return b;
        }

        // ---------------------------------------------------------------- oyun içi
        // Oyun sırasında sürekli görünen paneller: aynı çerçeve, ama eski sarımsı-kahve dolgu,
        // altın desen ve gümüş dış hat.

        /// <summary>Oyun içi panel çerçevesi.</summary>
        public static Image GamePanel(Image img)
        {
            Slice(img, _gamePanel);
            return img;
        }

        /// <summary>Oyun içi düğme: metalik altın çerçeve. Yazı tipi değişmez.</summary>
        public static Button GameButton(Button b)
        {
            Slice(b.GetComponent<Image>(), _gameButton);
            var label = b.GetComponentInChildren<Text>();
            if (label != null) { label.font = Font; label.fontStyle = FontStyle.Normal; label.color = Gold; }
            var colors = b.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.3f, 1.25f, 1.1f);
            colors.selectedColor = Color.white;
            // Pasifken de altın desen görünsün (yalnızca biraz sönük).
            colors.disabledColor = new Color(0.78f, 0.74f, 0.66f, 1f);
            b.colors = colors;
            return b;
        }

        /// <summary>Oyun içi panel başlığı: gotik yazı, altın renk, koyu gölge.</summary>
        public static Text GameTitle(Text t)
        {
            Label(t, Gold);
            var sh = t.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.8f);
            sh.effectDistance = new Vector2(2, -2);
            return t;
        }

        /// <summary>Üst durum şeridi: iki ucu sivri altıgen şerit.</summary>
        public static Image Banner(Image img)
        {
            Slice(img, _banner);
            return img;
        }

        /// <summary>Ad kutusu: lacivert, ince altın çerçeve, açık renk yazı.</summary>
        public static void Field(InputField f)
        {
            Slice(f.GetComponent<Image>(), _button);
            f.textComponent.color = Cream;
            var c = f.colors;
            c.normalColor = Color.white;
            c.highlightedColor = new Color(1.2f, 1.2f, 1.1f);
            c.selectedColor = new Color(1.25f, 1.2f, 1.05f);
            f.colors = c;
            f.caretColor = Cream;
        }

        /// <summary>Başlık ve düğme yazıları için gotik yazı tipi.</summary>
        public static Text Label(Text t, Color color)
        {
            t.font = Font;
            t.fontStyle = FontStyle.Normal;
            t.color = color;
            return t;
        }
    }
}
