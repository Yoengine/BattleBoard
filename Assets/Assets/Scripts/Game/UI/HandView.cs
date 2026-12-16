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
        private const float CardScale = CardW / 750f;
        public static float CardH => 1050f * CardScale;

        public RectTransform Root { get; }
        public event Action<int> PlayClicked;
        public event Action<int> SacrificeClicked;
        public event Action UndoClicked;

        private readonly GameAssets _assets;
        private readonly Text _title;
        private readonly RectTransform _row;
        private readonly Button _undo;
        private readonly List<GameObject> _widgets = new List<GameObject>();

        public HandView(Transform parent, GameAssets assets)
        {
            _assets = assets;
            Root = Ui.Rect("El", parent);
            Root.Anchor(new Vector2(0, 0), new Vector2(0, 0), new Vector2(676, 8), new Vector2(1228, CardH + 92));
            _title = Ui.Text("Başlık", Root, "", 22, Ui.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            _title.rectTransform.PlaceTopLeft(8, 0, 1000, 30);
            // Son fedayı geri alma düğmesi (yalnızca geri alınabilecek feda varken görünür).
            _undo = Ui.Button("Geri Al", Root, "Geri Al", () => UndoClicked?.Invoke(), 18);
            _undo.GetComponent<RectTransform>().PlaceTopLeft(1030, -2, 190, 32);
            _row = Ui.Rect("Kartlar", Root);
            _row.PlaceTopLeft(0, 32, 1240, CardH + 60);
        }

        public void Refresh(MatchController match, PlayerState owner)
        {
            foreach (var w in _widgets) UnityEngine.Object.Destroy(w);
            _widgets.Clear();

            bool canAct = match.CanSacrifice(owner);
            _title.text = $"{owner.Name} — Eldeki kartlar ({owner.Hand.Count})   |   Feda et: +1 enerji";
            int undoable = match.UndoableSacrifices(owner);
            _undo.gameObject.SetActive(undoable > 0);
            _undo.interactable = match.CanUndoSacrifice(owner);
            _undo.SetLabel(undoable > 1 ? $"Feda Geri Al ({undoable})" : "Fedayı Geri Al");

            int n = owner.Hand.Count;
            float spacing = n <= 1 ? 0 : Mathf.Min(CardW + 12, (1220 - CardW) / (n - 1));
            for (int i = 0; i < n; i++)
            {
                var card = owner.Hand[i];
                bool playable = match.CanPlay(owner, card, out string reason);
                _widgets.Add(BuildCard(i, card, i * spacing, playable, canAct, reason));
            }
        }

        private GameObject BuildCard(int index, CardDef card, float x, bool playable, bool canSacrifice, string reason)
        {
            var holder = Ui.Rect($"Kart {index}", _row);
            holder.PlaceTopLeft(x, 0, CardW, CardH + 56);

            var visual = BuildCardVisual(holder, _assets, card);
            visual.localScale = new Vector3(CardScale, CardScale, 1);
            visual.PlaceTopLeft(0, 0, 750, 1050);
            visual.localScale = new Vector3(CardScale, CardScale, 1);
            if (!playable)
            {
                var dim = Ui.Image("Soluk", holder, new Color(0, 0, 0, 0.35f));
                dim.rectTransform.PlaceTopLeft(0, 0, CardW, CardH);
                dim.raycastTarget = false;
            }

            var play = Ui.Button("Oyna", holder, "Oyna", () => PlayClicked?.Invoke(index), 20);
            play.GetComponent<RectTransform>().PlaceTopLeft(0, CardH + 6, CardW * 0.5f - 3, 44);
            play.interactable = playable;

            var sac = Ui.Button("Feda", holder, "Feda", () => SacrificeClicked?.Invoke(index), 20);
            sac.GetComponent<RectTransform>().PlaceTopLeft(CardW * 0.5f + 3, CardH + 6, CardW * 0.5f - 3, 44);
            sac.interactable = canSacrifice;
            return holder.gameObject;
        }

        /// <summary>750x1050 tasarım ölçüsünde kart görseli (çerçeve + metinler).</summary>
        public static RectTransform BuildCardVisual(Transform parent, GameAssets assets, CardDef card)
        {
            var root = Ui.Rect("Görsel", parent);
            root.PlaceTopLeft(0, 0, 750, 1050);

            // Görsel penceresi şeffaf: arkasına koyu zemin ve kart tipinin ikonu.
            var window = Ui.Image("Pencere", root, new Color(0.16f, 0.15f, 0.2f));
            window.rectTransform.PlaceTopLeft(60, 150, 630, 450);
            var icon = Ui.Raw("İkon", window.transform, TypeIcon(assets, card.Type));
            icon.rectTransform.Anchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 300));

            var frame = Ui.Raw("Çerçeve", root, Frame(assets, card.Type));
            frame.rectTransform.PlaceTopLeft(0, 0, 750, 1050);
            frame.raycastTarget = false;

            var name = Ui.Text("Ad", root, card.Name, 64, Ui.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            name.rectTransform.PlaceTopLeft(130, 45, 550, 80);
            var cost = Ui.Text("Maliyet", root, card.Cost.ToString(), 72, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            cost.rectTransform.PlaceTopLeft(10, 10, 110, 110);
            cost.gameObject.AddComponent<Outline>().effectColor = Color.black;

            // Baskılı İngilizce tip yazısının üzerini ört.
            var strip = Ui.Image("Tip Zemin", root, new Color(0.11f, 0.1f, 0.13f));
            strip.rectTransform.PlaceTopLeft(150, 618, 450, 40);
            var type = Ui.Text("Tip", root, CardDef.TypeName(card.Type).ToUpperInvariant(), 36, Ui.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            type.rectTransform.PlaceTopLeft(150, 612, 450, 50);

            var text = Ui.Text("Metin", root, card.Text, 52, Ui.Ink);
            text.rectTransform.PlaceTopLeft(85, 695, 580, 275);
            return root;
        }

        private static Texture Frame(GameAssets a, CardType t)
        {
            switch (t)
            {
                case CardType.Saldiri: return a.frameAttack;
                case CardType.Savunma: return a.frameDefense;
                case CardType.Yardimci: return a.frameUtility;
                default: return a.frameUpgrade;
            }
        }

        private static Texture TypeIcon(GameAssets a, CardType t)
        {
            switch (t)
            {
                case CardType.Saldiri: return a.iconSword;
                case CardType.Savunma: return a.iconShield;
                case CardType.Yardimci: return a.iconStar;
                default: return a.iconBolt;
            }
        }
    }
}
