using System;
using UnityEngine;
using UnityEngine.UI;
using ZarDuello.Core;

namespace ZarDuello.Game
{
    /// <summary>
    /// Kahraman seçim ekranı. Oyuncular sırayla seçer (hotseat); bilgisayara karşı modda
    /// yalnızca 1. oyuncu seçer, bilgisayar ondan farklı bir kahraman alır.
    /// Her kartta portre (yer tutucu), ad, unvan, açıklama ve yeteneklerin özeti görünür.
    /// </summary>
    public sealed class HeroSelectView
    {
        private const float CardW = 540, CardH = 720, Gap = 36;

        private readonly GameObject _root;
        private readonly Text _title;
        private readonly Text[] _pickedLabels;
        private readonly Image[] _cardFrames;

        private GameMode _mode;
        private string[] _names;
        private HeroDef _firstPick;
        private Action<HeroDef, HeroDef> _onDone;

        public bool IsOpen => _root.activeSelf;

        public HeroSelectView(Transform canvas, Action onBack)
        {
            var bg = Ui.Image("Kahraman Seçimi", canvas, MenuStyle.Backdrop);
            bg.rectTransform.Stretch();
            _root = bg.gameObject;

            _title = MenuStyle.Label(Ui.Text("Başlık", bg.transform, "", 60, Ui.Gold), MenuStyle.Gold);
            _title.rectTransform.Anchor(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(1600, 80));

            var heroes = HeroDatabase.All;
            _pickedLabels = new Text[heroes.Count];
            _cardFrames = new Image[heroes.Count];
            float totalW = heroes.Count * CardW + (heroes.Count - 1) * Gap;
            for (int i = 0; i < heroes.Count; i++)
            {
                float x = -totalW / 2 + i * (CardW + Gap) + CardW / 2;
                BuildCard(bg.transform, heroes[i], i, new Vector2(x, 0));
            }

            var back = MenuStyle.Button(Ui.Button("Geri", bg.transform, "Geri", () => { Hide(); onBack?.Invoke(); }, 30));
            back.GetComponent<RectTransform>().Anchor(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(260, 60));

            _root.SetActive(false);
        }

        private void BuildCard(Transform parent, HeroDef hero, int index, Vector2 pos)
        {
            var card = MenuStyle.Panel(Ui.Image($"Kart {hero.Name}", parent, Ui.Dark), topOrnament: true);
            card.rectTransform.Anchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(CardW, CardH));
            _cardFrames[index] = card;
            var t = card.transform;

            var portrait = HeroVisuals.Portrait(t, hero, 80);
            portrait.PlaceTopLeft(30, 34, 150, 150);

            var name = MenuStyle.Label(Ui.Text("Ad", t, hero.Name, 46, Ui.Gold, TextAnchor.MiddleLeft), MenuStyle.Gold);
            name.rectTransform.PlaceTopLeft(198, 36, CardW - 228, 56);
            var title = Ui.Text("Unvan", t, hero.Title, 26, new Color(0.75f, 0.72f, 0.85f), TextAnchor.MiddleLeft);
            MenuStyle.Label(title, new Color(0.78f, 0.76f, 0.9f));
            title.rectTransform.PlaceTopLeft(198, 92, CardW - 228, 40);
            _pickedLabels[index] = Ui.Text("Seçildi", t, "", 24, new Color(0.5f, 1f, 0.5f), TextAnchor.MiddleLeft, FontStyle.Bold);
            MenuStyle.Label(_pickedLabels[index], new Color(0.5f, 1f, 0.5f));
            _pickedLabels[index].rectTransform.PlaceTopLeft(198, 136, CardW - 228, 40);

            var desc = Ui.Text("Açıklama", t, hero.Description, 24, MenuStyle.Cream, TextAnchor.UpperLeft);
            desc.rectTransform.PlaceTopLeft(32, 196, CardW - 64, 76);

            var header = MenuStyle.Label(Ui.Text("Yetenekler Başlık", t, "Yetenekler", 28, Ui.Gold, TextAnchor.MiddleLeft), MenuStyle.Gold);
            header.rectTransform.PlaceTopLeft(32, 272, 300, 32);
            // Her yetenek tek satır: ad (şart): etki.
            string abilities = "";
            foreach (var a in hero.Abilities)
                abilities += $"<b>{a.Name}</b> <color=#e0a060>({a.Requirement})</color>: {a.EffectText}\n";
            if (hero.Defence != null)
                abilities += $"<b>Savunma – {hero.Defence.Name}</b> <color=#80b0e0>({hero.Defence.Requirement})</color>: {hero.Defence.EffectText}\n";
            if (hero.Passive != null)
                abilities += $"<b>Pasif – {hero.Passive.Name}</b>: {hero.Passive.Text}\n";
            if (hero.Dice != null)
                abilities += $"<color=#c0c0c0>Zar: {hero.Dice.Describe()}</color>\n";
            var list = Ui.Text("Yetenekler", t, abilities.TrimEnd(), 22, new Color(0.9f, 0.9f, 0.9f), TextAnchor.UpperLeft);
            list.supportRichText = true;
            list.rectTransform.PlaceTopLeft(32, 306, CardW - 64, CardH - 306 - 104);

            var pick = MenuStyle.Button(Ui.Button("Seç", t, "Seç", () => Pick(hero, index), 32));
            pick.GetComponent<RectTransform>().PlaceTopLeft(CardW / 2 - 140, CardH - 92, 280, 64);
        }

        /// <summary>Seçimi başlatır. Bitince onDone(1. oyuncunun kahramanı, 2. oyuncunun kahramanı) çağrılır.</summary>
        public void Show(GameMode mode, string player1, string player2, Action<HeroDef, HeroDef> onDone)
        {
            _mode = mode;
            _names = new[] { player1, player2 };
            _onDone = onDone;
            _firstPick = null;
            foreach (var l in _pickedLabels) l.text = "";
            foreach (var f in _cardFrames) f.color = Color.white;
            _title.text = $"{player1}, kahramanını seç";
            _root.SetActive(true);
        }

        public void Hide() => _root.SetActive(false);

        private void Pick(HeroDef hero, int index)
        {
            if (_firstPick == null)
            {
                _firstPick = hero;
                if (_mode == GameMode.VsComputer)
                {
                    // Bilgisayar oyuncudan farklı bir kahraman seçer.
                    var cpu = AiBrain.ChooseHero(hero, new SystemRandom());
                    _onDone?.Invoke(hero, cpu);
                    return;
                }
                // Hotseat: sıra 2. oyuncuda. Aynı kahramanı seçmek de serbest.
                _pickedLabels[index].text = $"Seçen: {_names[0]}";
                _cardFrames[index].color = MenuStyle.PickedTint;
                _title.text = $"{_names[1]}, kahramanını seç";
                return;
            }
            _onDone?.Invoke(_firstPick, hero);
        }
    }
}
