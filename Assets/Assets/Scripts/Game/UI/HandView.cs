using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ZarDuello.Core;

namespace ZarDuello.Game
{
    /// <summary>Karar veren oyuncunun elini gösterir; her kartın altında Oyna / Feda düğmeleri vardır.</summary>
    public sealed class HandView
    {
        public const float CardW = 170f;
        /// <summary>Üst üste binen kartlarda en az bu kadar aralık kalır ("Feda" düğmesi tıklanabilir kalsın).</summary>
        private const float MinOverlapSpacing = 150f;
        private const float CardScale = CardW / 750f;
        public static float CardH => 1050f * CardScale;
        /// <summary>El alanı: sol alttaki oyuncu panosu ve kart yuvalarının sağında, ekranın sağ alt köşesi.</summary>
        public const float Left = 1110f, Width = 1920f - 16f - Left;
        /// <summary>El alanının (Geri Al düğmesi dahil) ekranın altından yüksekliği.</summary>
        public static float TopY => 8 + CardH + 92;

        public RectTransform Root { get; }
        public event Action<int> PlayClicked;
        public event Action<int> SacrificeClicked;
        public event Action UndoClicked;

        private readonly GameAssets _assets;
        private readonly Text _title;
        private readonly RectTransform _row;
        private readonly Button _undo;
        private readonly List<GameObject> _widgets = new List<GameObject>();

        /// <summary>Elin sahibine sorulan soru / el bilgisi (orta şeritte gösterilir).</summary>
        public string Title => _title.text;

        public HandView(Transform parent, GameAssets assets)
        {
            _assets = assets;
            Root = Ui.Rect("El", parent);
            Root.Anchor(new Vector2(0, 0), new Vector2(0, 0), new Vector2(Left, 8), new Vector2(Width, CardH + 92));
            _title = Ui.Text("Başlık", Root, "", 22, Ui.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            _title.rectTransform.PlaceTopLeft(0, 0, Width - 200, 30);
            // Soru artık masanın orta şeridinde, oyuncunun kendi tarafında gösterilir (GameDirector).
            _title.gameObject.SetActive(false);
            // Son fedayı geri alma düğmesi (yalnızca geri alınabilecek feda varken görünür).
            _undo = MenuStyle.GameButton(Ui.Button("Geri Al", Root, "Geri Al", () => UndoClicked?.Invoke(), 18));
            _undo.GetComponent<RectTransform>().PlaceTopLeft(Width - 190, -2, 190, 32);
            _row = Ui.Rect("Kartlar", Root);
            _row.PlaceTopLeft(0, 32, Width, CardH + 60);
        }

        public void Refresh(MatchController match, PlayerState owner)
        {
            foreach (var w in _widgets) UnityEngine.Object.Destroy(w);
            _widgets.Clear();

            bool canAct = match.CanSacrifice(owner);
            // Tepki penceresinde söz bu oyuncudaysa soru başlıkta sorulur ve oynanabilir kartlar parlar.
            bool asked = match.InResponse && match.Window.Holder == owner.Index;
            _title.text = asked
                ? (match.Window.Kind == ResponseKind.LastDefence
                    ? $"{owner.Name}: Savunma kartı oynayacak mısın? ({owner.Hand.Count} kart)"
                    : $"{owner.Name}: Kart oynamak istiyor musun? ({owner.Hand.Count} kart)")
                : $"{owner.Name}: eldeki kartlar ({owner.Hand.Count})  |  Feda: enerji kazandırır";
            int undoable = match.UndoableSacrifices(owner);
            _undo.gameObject.SetActive(undoable > 0);
            _undo.interactable = match.CanUndoSacrifice(owner);
            _undo.SetLabel(undoable > 1 ? $"Feda Geri Al ({undoable})" : "Fedayı Geri Al");

            // Kartlar tam boyda kalır; sığmazsa önce biraz üst üste biner (düğmeler görünür kalacak kadar),
            // o da yetmezse hepsi birlikte küçülür.
            int n = owner.Hand.Count;
            float k = 1f, spacing = CardW + 12;
            if (n > 1 && (n - 1) * spacing + CardW > Width)
            {
                spacing = (Width - CardW) / (n - 1);
                if (spacing < MinOverlapSpacing)
                {
                    k = Mathf.Min(1f, (Width + 12) / (n * (CardW + 12)));
                    spacing = (CardW + 12) * k;
                }
            }
            for (int i = 0; i < n; i++)
            {
                var card = owner.Hand[i];
                bool playable = match.CanPlay(owner, card);
                _widgets.Add(BuildCard(i, card, i * spacing, k, playable, canAct, asked && playable));
            }
        }

        private GameObject BuildCard(int index, CardDef card, float x, float scale, bool playable, bool canSacrifice, bool highlight)
        {
            var holder = Ui.Rect($"Kart {index}", _row);
            // Küçülen kartlar alta hizalı kalsın.
            holder.PlaceTopLeft(x, (CardH + 56) * (1 - scale), CardW, CardH + 56);
            holder.localScale = new Vector3(scale, scale, 1);

            var visual = BuildCardVisual(holder, _assets, card);
            visual.localScale = new Vector3(CardScale, CardScale, 1);
            visual.PlaceTopLeft(0, 0, 750, 1050);
            visual.localScale = new Vector3(CardScale, CardScale, 1);
            if (highlight)
            {
                // Tepki olarak oynanabilecek kart: altın çerçeve.
                var glow = Ui.Image("Parlama", holder, Ui.Gold);
                glow.rectTransform.PlaceTopLeft(-5, -5, CardW + 10, CardH + 10);
                glow.rectTransform.SetAsFirstSibling(); // kartın arkasında kalsın
                glow.raycastTarget = false;
            }
            if (!playable)
            {
                var dim = Ui.Image("Soluk", holder, new Color(0, 0, 0, 0.35f));
                dim.rectTransform.PlaceTopLeft(0, 0, CardW, CardH);
                dim.raycastTarget = false;
            }

            var play = MenuStyle.GameButton(Ui.Button("Oyna", holder, "Oyna", () => PlayClicked?.Invoke(index), 20));
            play.GetComponent<RectTransform>().PlaceTopLeft(0, CardH + 6, CardW * 0.5f - 3, 44);
            play.interactable = playable;

            var sac = MenuStyle.GameButton(Ui.Button("Feda", holder, "Feda", () => SacrificeClicked?.Invoke(index), 20));
            sac.GetComponent<RectTransform>().PlaceTopLeft(CardW * 0.5f + 3, CardH + 6, CardW * 0.5f - 3, 44);
            sac.interactable = canSacrifice;
            return holder.gameObject;
        }

        /// <summary>750x1050 tasarım ölçüsünde kart görseli (çerçeve + metinler).</summary>
        public static RectTransform BuildCardVisual(Transform parent, GameAssets assets, CardDef card)
        {
            var root = Ui.Rect("Görsel", parent);
            root.PlaceTopLeft(0, 0, 750, 1050);

            // Çerçevenin görsel penceresinde renge göre girdaplı zemin var; ikon onun üstünde durur.
            var frame = Ui.Raw("Çerçeve", root, Frame(assets, card.Color));
            frame.rectTransform.PlaceTopLeft(0, 0, 750, 1050);
            var window = Ui.Rect("Pencere", root);
            window.PlaceTopLeft(60, 150, 630, 450);
            var icon = Ui.Raw("İkon", window, ColorIcon(assets, card.Color));
            icon.rectTransform.Anchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 300));
            icon.raycastTarget = false;
            // Alt basılıyken imleç kartın üstündeyse kart büyük gösterilir.
            root.gameObject.AddComponent<ZoomSource>();

            var name = Ui.Text("Ad", root, card.Name, 64, Ui.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            name.rectTransform.PlaceTopLeft(130, 45, 550, 80);
            var cost = Ui.Text("Maliyet", root, card.Cost.ToString(), 72, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            cost.rectTransform.PlaceTopLeft(10, 10, 110, 110);
            cost.gameObject.AddComponent<Outline>().effectColor = Color.black;

            // Baskılı İngilizce tip yazısının üzerini ört.
            var strip = Ui.Image("Tip Zemin", root, new Color(0.11f, 0.1f, 0.13f));
            strip.rectTransform.PlaceTopLeft(150, 618, 450, 40);
            // Renk etiketi: kartın ne zaman oynanabileceğini söyler (ANA / SAVAŞ / TEPKİ).
            var type = Ui.Text("Tip", root, CardColorInfo.Label(card.Color), 36, Ui.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            type.rectTransform.PlaceTopLeft(150, 612, 450, 50);

            var text = Ui.Text("Metin", root, card.Text, 52, Ui.Ink);
            text.rectTransform.PlaceTopLeft(85, 695, 580, 275);
            return root;
        }

        /// <summary>Çerçeve kartın rengine göre: yeşil, mavi, kırmızı, beyaz.</summary>
        private static Texture Frame(GameAssets a, CardColor c)
        {
            switch (c)
            {
                case CardColor.Yesil: return a.frameUtility;   // yeşil çerçeve
                case CardColor.Mavi: return a.frameDefense;    // mavi çerçeve
                case CardColor.Beyaz: return a.frameWhite != null ? a.frameWhite : a.frameUpgrade; // beyaz çerçeve
                default: return a.frameAttack;                 // kırmızı çerçeve
            }
        }

        /// <summary>Kart görseli gelene kadar pencerede renge göre ikon.</summary>
        private static Texture ColorIcon(GameAssets a, CardColor c)
        {
            switch (c)
            {
                case CardColor.Yesil: return a.iconStar;
                case CardColor.Mavi: return a.iconSword;
                case CardColor.Beyaz: return a.iconEnergy;
                default: return a.iconShield;
            }
        }
    }
}
