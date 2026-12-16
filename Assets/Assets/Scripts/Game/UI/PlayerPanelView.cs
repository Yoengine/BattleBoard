using System;
using UnityEngine;
using UnityEngine.UI;
using ZarDuello.Core;

namespace ZarDuello.Game
{
    /// <summary>
    /// player_board.png (2048x1024) üzerine canlı değerleri yerleştiren oyuncu paneli:
    /// kahraman, can, enerji, 6 yetenek, durum efektleri, deste/atılan sayıları.
    /// </summary>
    public sealed class PlayerPanelView
    {
        public const float Width = 640f;
        private const float S = Width / 2048f;

        public RectTransform Root { get; }
        public event Action<int> AbilityClicked;

        private readonly Text _name, _hp, _energy, _deck, _discard, _bonus;
        private readonly Button[] _abilityButtons = new Button[6];
        private readonly Image[] _abilityBacks = new Image[6];
        private readonly Text[] _statusCounts = new Text[3];
        private readonly Image[] _statusDim = new Image[3];
        private readonly Image _activeFrame;
        private readonly Image _hpFlash;
        private float _flashTime;

        public PlayerPanelView(Transform parent, GameAssets assets, PlayerState player)
        {
            Root = Ui.Rect($"Panel {player.Name}", parent);
            Root.sizeDelta = new Vector2(Width, Width / 2f);

            _activeFrame = Ui.Image("Aktif Çerçeve", Root, new Color(1f, 0.85f, 0.3f, 0.0f));
            _activeFrame.rectTransform.Stretch(-6);

            var board = Ui.Raw("Pano", Root, assets.playerBoard);
            board.rectTransform.Stretch();
            board.raycastTarget = false;

            // Portre alanı: baskılı yazıyı ört; kahraman adı ve unvanı (portre görseli sonradan eklenecek).
            // Portre görseli gelene kadar kahramanın renginde koyu bir yer tutucu.
            var portrait = Ui.Image("Portre", Root, Color.Lerp(new Color(0.12f, 0.11f, 0.16f), HeroVisuals.Color(player.Hero), 0.45f));
            Place(portrait.rectTransform, 52, 52, 376, 476);
            portrait.raycastTarget = false;
            _name = Ui.Text("Ad", Root, player.Name, 30, Ui.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(_name.rectTransform, 60, 70, 360, 160);
            var hero = Ui.Text("Kahraman", Root, $"{player.Hero.Name}\n<size=18>{player.Hero.Title}</size>", 24,
                new Color(0.75f, 0.72f, 0.85f));
            hero.supportRichText = true;
            Place(hero.rectTransform, 60, 250, 360, 160);
            _bonus = Ui.Text("Bonus", Root, "", 20, new Color(0.9f, 0.9f, 0.6f));
            Place(_bonus.rectTransform, 60, 420, 360, 100);

            // Can ve enerji değerleri: baskılı "00" yazısının üzerini ört.
            _hp = NumberBox(Root, 190, 645, 230, 85, new Color(1f, 0.45f, 0.55f));
            _hpFlash = Ui.Image("Can Parlama", Root, new Color(1, 0, 0, 0));
            Place(_hpFlash.rectTransform, 44, 574, 392, 162);
            _hpFlash.raycastTarget = false;
            _energy = NumberBox(Root, 190, 845, 230, 85, new Color(0.3f, 0.85f, 0.95f));

            // Yetenekler (3x2).
            for (int i = 0; i < 6; i++)
            {
                int col = i % 3, row = i / 3;
                float x = 490 + col * 400, y = 50 + row * 330;
                var ability = player.Hero.Abilities[i];
                int idx = i;
                var back = Ui.Image($"Yetenek {i + 1}", Root, Ui.Parchment);
                Place(back.rectTransform, x, y, 360, 290);
                var btn = back.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => AbilityClicked?.Invoke(idx));
                _abilityButtons[i] = btn;
                _abilityBacks[i] = back;

                var title = Ui.Text("Ad", back.transform, ability.Name, 24, Ui.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
                title.rectTransform.PlaceTopLeft(4, 4, 192, 44);
                var req = Ui.Text("Şart", back.transform, ability.Requirement, 22, new Color(0.6f, 0.15f, 0.1f), TextAnchor.MiddleCenter, FontStyle.Bold);
                req.rectTransform.PlaceTopLeft(4, 48, 192, 30);
                var fx = Ui.Text("Etki", back.transform, ability.EffectText, 18, Ui.Ink);
                fx.rectTransform.PlaceTopLeft(6, 80, 188, 76);
                ScaleChildren(back.rectTransform, 360 * S, 290 * S, 200, 160);
            }

            // Durum efektleri: ilk üç daire Zehir, Sersemletme, Kalkan.
            float[] cx = { 615, 800, 985 };
            for (int i = 0; i < 3; i++)
            {
                var dim = Ui.Image("Soluk", Root, new Color(0.08f, 0.07f, 0.1f, 0.7f));
                Place(dim.rectTransform, cx[i] - 72, 803, 144, 144);
                dim.raycastTarget = false;
                _statusDim[i] = dim;
                var t = Ui.Text("Sayı", Root, "", 30, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                var shadow = t.gameObject.AddComponent<Outline>();
                shadow.effectColor = Color.black;
                Place(t.rectTransform, cx[i] + 10, 890, 80, 60);
                _statusCounts[i] = t;
            }

            _deck = Ui.Text("Deste", Root, "", 34, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(_deck.rectTransform, 1710, 300, 290, 100);
            _discard = Ui.Text("Atılan", Root, "", 34, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(_discard.rectTransform, 1710, 770, 290, 100);
        }

        private static void Place(RectTransform rt, float px, float py, float pw, float ph)
            => rt.PlaceTopLeft(px * S, py * S, pw * S, ph * S);

        /// <summary>Yetenek kutusu içeriğini (360x150 tasarım alanı) kutu boyutuna sığdırır.</summary>
        private static void ScaleChildren(RectTransform box, float w, float h, float designW, float designH)
        {
            var content = Ui.Rect("İçerik", box);
            content.PlaceTopLeft(0, 0, designW, designH);
            float k = Mathf.Min(w / designW, h / designH);
            content.localScale = new Vector3(k, k, 1);
            content.anchoredPosition = new Vector2((w - designW * k) * 0.5f, -(h - designH * k) * 0.5f);
            var children = new System.Collections.Generic.List<Transform>();
            foreach (Transform c in box) if (c != content) children.Add(c);
            foreach (var c in children) c.SetParent(content, false);
        }

        private static Text NumberBox(Transform parent, float px, float py, float pw, float ph, Color color)
        {
            var cover = Ui.Image("Değer Zemin", parent, new Color(0.12f, 0.11f, 0.16f, 1f));
            Place(cover.rectTransform, px, py, pw, ph);
            cover.raycastTarget = false;
            var t = Ui.Text("Değer", cover.transform, "00", 34, color, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.rectTransform.Stretch();
            return t;
        }

        public void Refresh(MatchController match, PlayerState p)
        {
            _name.text = p.Name;
            _hp.text = $"{p.Hp}";
            _energy.text = $"{p.Energy}";
            _deck.text = p.Deck.Count.ToString();
            _discard.text = p.Discard.Count.ToString();

            string bonus = "";
            if (p.NextAttackBonus > 0) bonus += $"Sonraki saldırı +{p.NextAttackBonus}\n";
            if (p.PermanentDamageBonus > 0) bonus += $"Kalıcı hasar +{p.PermanentDamageBonus}\n";
            if (p.PermanentBlockBonus > 0) bonus += $"Kalıcı engel +{p.PermanentBlockBonus}\n";
            if (p.BonusRollsThisTurn > 0) bonus += $"Ek atış +{p.BonusRollsThisTurn}";
            _bonus.text = bonus;

            var types = new[] { StatusType.Zehir, StatusType.Sersemletme, StatusType.Kalkan };
            for (int i = 0; i < 3; i++)
            {
                int n = p.Status(types[i]);
                _statusCounts[i].text = n > 0 ? n.ToString() : "";
                _statusDim[i].enabled = n == 0;
            }

            bool isActive = match.Active == p && match.Phase != Phase.GameOver;
            _activeFrame.color = isActive ? new Color(1f, 0.85f, 0.3f, 0.85f) : new Color(0, 0, 0, 0);

            bool battle = match.Phase == Phase.Battle;
            var available = isActive && battle && match.BattleStep == BattleStep.Ability && !match.InResponse ? match.AvailableAbilities() : null;
            bool showDice = isActive && battle && match.Dice.HasRolled;
            var result = showDice ? match.CurrentResult : default;
            for (int i = 0; i < 6; i++)
            {
                bool selectable = available != null && available.Contains(i);
                bool met = showDice && p.Hero.Abilities[i].IsMet(result);
                _abilityButtons[i].interactable = selectable;
                _abilityBacks[i].color = selectable ? new Color(1f, 0.95f, 0.6f)
                    : met ? new Color(0.95f, 0.92f, 0.7f) : Ui.Parchment;
                var outline = _abilityBacks[i].GetComponent<Outline>();
                if (selectable || met)
                {
                    if (outline == null) outline = _abilityBacks[i].gameObject.AddComponent<Outline>();
                    outline.effectColor = selectable ? new Color(1f, 0.6f, 0.1f) : new Color(0.4f, 0.8f, 0.3f);
                    outline.effectDistance = new Vector2(3, -3);
                }
                else if (outline != null) UnityEngine.Object.Destroy(outline);
            }
        }

        public void FlashDamage() { _flashTime = 0.6f; }

        public void Tick(float dt)
        {
            if (_flashTime <= 0) return;
            _flashTime -= dt;
            _hpFlash.color = new Color(1, 0.1f, 0.1f, Mathf.Clamp01(_flashTime) * 0.6f);
        }
    }
}
