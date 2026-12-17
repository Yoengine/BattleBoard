using System;
using UnityEngine;
using UnityEngine.UI;
using ZarDuello.Core;

namespace ZarDuello.Game
{
    /// <summary>
    /// player_board.png (2048x1024) üzerine canlı değerleri yerleştiren oyuncu paneli:
    /// kahraman, can, enerji, yetenekler (6 ya da daha fazla; varsa savunma yeteneği), durum efektleri,
    /// deste/atılan sayıları.
    /// </summary>
    public sealed class PlayerPanelView
    {
        public const float Width = 640f;
        private const float S = Width / 2048f;
        /// <summary>Pano görselinin tasarım genişliği (deste/atılan kutuları çıkarıldı: 2048 yerine 1720).</summary>
        public const float DesignWidth = 1720f;
        /// <summary>Panonun canvas genişliği (yükseklik Width / 2).</summary>
        public const float CanvasWidth = DesignWidth * S;

        public RectTransform Root { get; }
        public event Action<int> AbilityClicked;
        /// <summary>Pasif özellik kutusuna tıklandı (ör. büyücünün zar bükmesi).</summary>
        public event Action PassiveClicked;

        private readonly Text _name, _hp, _energy, _bonus;
        // Eldeki kartlar: adın altında kapalı kart arkaları yelpazesi ve sayısı.
        private readonly RectTransform _handRow;
        private readonly Text _handCount;
        private int _shownHand = -1;
        private const int MaxHandBacks = 10;
        private readonly Button[] _abilityButtons;
        private readonly Image[] _abilityBacks;
        // Durum daireleri: ilk üçü Zehir, Sersemletme, Kalkan; son üçü o an elde olan diğer efekt ve tokenler.
        private static readonly StatusType[] FixedStatuses = { StatusType.Zehir, StatusType.Sersemletme, StatusType.Kalkan };
        private static readonly StatusType[] ExtraStatuses =
            { StatusType.Koruma, StatusType.Ates, StatusType.BuyuCemberi, StatusType.Kervan, StatusType.Su, StatusType.Kasirga };
        private readonly Text[] _statusCounts = new Text[6];
        private readonly Text[] _statusLabels = new Text[6];
        private readonly Image[] _statusDim = new Image[6];
        private readonly RawImage[] _statusIcons = new RawImage[6];
        /// <summary>Her dairede o an gösterilen efekt (boşsa null): Alt ile büyütmede açıklaması gösterilir.</summary>
        private readonly StatusType?[] _slotStatus = new StatusType?[6];
        private readonly GameAssets _assets;
        private PlayerState _player;
        private Image _passiveBack;
        private readonly Image _activeFrame;
        private readonly Image _hpFlash;
        private float _flashTime;
        // Cam görünümü: kahraman görseli olan panoda tüm kutular tek renk ve neredeyse saydam;
        // durum (seçilebilir / şartı tutuyor) dolguyla değil kenar rengiyle gösterilir.
        private bool _glass;
        private Color _glassFill; // kahramana göre (HeroVisuals.GlassTint)
        private static readonly Color GlassText = new Color(0.97f, 0.95f, 1f);
        private static readonly Color GlassReq = new Color(1f, 0.85f, 0.45f);
        private static readonly Color GlassEdge = new Color(Ui.Gold.r, Ui.Gold.g, Ui.Gold.b, 0.6f);
        private const float GlassEdgeWidth = 2f, GlassEdgeWidthState = 3f;
        private Image[][] _abilityEdges;
        private Image[] _passiveEdges;

        private Color Fill(Color normal) => _glass ? _glassFill : normal;
        private Color Ink(Color normal) => _glass ? GlassText : normal;
        private Color Req(Color normal) => _glass ? GlassReq : normal;

        public PlayerPanelView(Transform parent, GameAssets assets, PlayerState player)
        {
            _assets = assets;
            Root = Ui.Rect($"Panel {player.Name}", parent);
            Root.sizeDelta = new Vector2(CanvasWidth, Width / 2f);

            _activeFrame = Ui.Image("Aktif Çerçeve", Root, new Color(1f, 0.85f, 0.3f, 0.0f));
            _activeFrame.rectTransform.Stretch(-6);

            var board = Ui.Raw("Pano", Root, assets.playerBoard);
            board.rectTransform.Stretch();
            board.raycastTarget = false;

            // Kahramana özel pano görseli: panonun üstüne, yetenek kutularının altına serilir.
            // Görsel varsa kutular cam gibi saydam olur, böylece karakter kutuların arkasından görünür.
            var art = HeroVisuals.BoardArt(assets, player.Hero);
            if (art != null)
            {
                var artImg = Ui.Raw("Kahraman Görseli", Root, art);
                artImg.rectTransform.Stretch();
                artImg.raycastTarget = false;
                _glass = true;
                _glassFill = HeroVisuals.GlassTint(player.Hero);
            }

            // Portre alanı: baskılı yazıyı ört; kahraman adı ve unvanı (portre görseli sonradan eklenecek).
            // Portre görseli gelene kadar kahramanın renginde koyu bir yer tutucu.
            var portrait = Ui.Image("Portre", Root, Color.Lerp(new Color(0.12f, 0.11f, 0.16f), HeroVisuals.Color(player.Hero), 0.45f));
            Place(portrait.rectTransform, 52, 52, 376, 476);
            portrait.raycastTarget = false;
            _name = Ui.Text("Ad", Root, player.Name, 30, Ui.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(_name.rectTransform, 60, 60, 360, 90);
            _handRow = Ui.Rect("El Kartları", Root);
            Place(_handRow, 60, 155, 360, 150);
            _handCount = Ui.Text("El Sayısı", Root, "", 30, Color.white, TextAnchor.MiddleRight, FontStyle.Bold);
            Place(_handCount.rectTransform, 260, 250, 160, 60);
            _handCount.gameObject.AddComponent<Outline>().effectColor = Color.black;
            _handCount.raycastTarget = false;
            var hero = Ui.Text("Kahraman", Root, $"{player.Hero.Name}\n<size=18>{player.Hero.Title}</size>", 24,
                new Color(0.75f, 0.72f, 0.85f));
            hero.supportRichText = true;
            Place(hero.rectTransform, 60, 300, 360, 120);
            _bonus = Ui.Text("Bonus", Root, "", 20, new Color(0.9f, 0.9f, 0.6f));
            Place(_bonus.rectTransform, 60, 420, 360, 100);

            // Can ve enerji değerleri: baskılı "00" yazısının üzerini ört.
            _hp = NumberBox(Root, 190, 645, 230, 85, new Color(1f, 0.45f, 0.55f));
            _hpFlash = Ui.Image("Can Parlama", Root, new Color(1, 0, 0, 0));
            Place(_hpFlash.rectTransform, 44, 574, 392, 162);
            _hpFlash.raycastTarget = false;
            _energy = NumberBox(Root, 190, 845, 230, 85, new Color(0.3f, 0.85f, 0.95f));

            // Yetenekler iki satırda: önce saldırılar, sonra (varsa) pasif ve savunma yeteneği.
            var abilities = player.Hero.Abilities;
            var defence = player.Hero.Defence;
            var passive = player.Hero.Passive;
            int boxes = abilities.Count + (passive != null ? 1 : 0) + (defence != null ? 1 : 0);
            int cols = Math.Max(3, (boxes + 1) / 2);
            float pitch = 1200f / cols, boxW = cols == 3 ? 360 : pitch - 20;
            _abilityButtons = new Button[abilities.Count];
            _abilityBacks = new Image[abilities.Count];
            _abilityEdges = new Image[abilities.Count][];
            for (int i = 0; i < boxes; i++)
            {
                int col = i % cols, row = i / cols;
                float x = 490 + col * pitch, y = 50 + row * 330;
                if (i == abilities.Count && passive != null)
                {
                    // Pasif özellik: bir yetenek kutusunu doldurur; tıklanınca kullanılır.
                    _passiveBack = Ui.Image("Pasif", Root, Fill(new Color(0.86f, 0.8f, 0.95f)));
                    Place(_passiveBack.rectTransform, x, y, boxW, 290);
                    _passiveBack.gameObject.AddComponent<ZoomSource>();
                    var pbtn = _passiveBack.gameObject.AddComponent<Button>();
                    pbtn.transition = Selectable.Transition.None;
                    pbtn.onClick.AddListener(() => PassiveClicked?.Invoke());
                    var pt = Ui.Text("Ad", _passiveBack.transform, $"PASİF\n{passive.Name}", 22, Ink(Ui.Ink), TextAnchor.MiddleCenter, FontStyle.Bold);
                    pt.rectTransform.PlaceTopLeft(4, 4, 192, 60);
                    var pfx = Ui.Text("Etki", _passiveBack.transform, passive.Text, 18, Ink(Ui.Ink));
                    pfx.rectTransform.PlaceTopLeft(6, 70, 188, 86);
                    ScaleChildren(_passiveBack.rectTransform, boxW * S, 290 * S, 200, 160);
                    _passiveEdges = GlassBox(_passiveBack);
                    continue;
                }
                if (i >= abilities.Count)
                {
                    // Savunma yeteneği: tıklanmaz, Defence'ta savunma zarlarını bu belirler.
                    var dback = Ui.Image("Savunma", Root, Fill(new Color(0.78f, 0.86f, 0.95f)));
                    Place(dback.rectTransform, x, y, boxW, 290);
                    dback.raycastTarget = true; // tıklanmaz ama Alt ile büyütülebilsin
                    dback.gameObject.AddComponent<ZoomSource>();
                    var dt = Ui.Text("Ad", dback.transform, $"SAVUNMA\n{defence.Name}", 22, Ink(Ui.Ink), TextAnchor.MiddleCenter, FontStyle.Bold);
                    dt.rectTransform.PlaceTopLeft(4, 4, 192, 60);
                    var dr = Ui.Text("Şart", dback.transform, defence.Requirement, 20, Req(new Color(0.15f, 0.25f, 0.6f)), TextAnchor.MiddleCenter, FontStyle.Bold);
                    dr.rectTransform.PlaceTopLeft(4, 64, 192, 26);
                    var dfx = Ui.Text("Etki", dback.transform, defence.EffectText, 18, Ink(Ui.Ink));
                    dfx.rectTransform.PlaceTopLeft(6, 92, 188, 64);
                    ScaleChildren(dback.rectTransform, boxW * S, 290 * S, 200, 160);
                    GlassBox(dback);
                    continue;
                }
                var ability = abilities[i];
                int idx = i;
                var back = Ui.Image($"Yetenek {i + 1}", Root, Fill(Ui.Parchment));
                Place(back.rectTransform, x, y, boxW, 290);
                back.gameObject.AddComponent<ZoomSource>();
                var btn = back.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => AbilityClicked?.Invoke(idx));
                _abilityButtons[i] = btn;
                _abilityBacks[i] = back;

                var title = Ui.Text("Ad", back.transform, ability.Name, 24, Ink(Ui.Ink), TextAnchor.MiddleCenter, FontStyle.Bold);
                title.rectTransform.PlaceTopLeft(4, 4, 192, 44);
                var req = Ui.Text("Şart", back.transform, ability.Requirement, 22, Req(new Color(0.6f, 0.15f, 0.1f)), TextAnchor.MiddleCenter, FontStyle.Bold);
                req.rectTransform.PlaceTopLeft(4, 48, 192, 30);
                var fx = Ui.Text("Etki", back.transform, ability.EffectText, 18, Ink(Ui.Ink));
                fx.rectTransform.PlaceTopLeft(6, 80, 188, 76);
                ScaleChildren(back.rectTransform, boxW * S, 290 * S, 200, 160);
                _abilityEdges[i] = GlassBox(back);
            }

            // Durum efektleri: ilk üç daire Zehir, Sersemletme, Kalkan; sonraki üçü tokenler.
            float[] cx = { 615, 800, 985, 1170, 1355, 1540 };
            for (int i = 0; i < 6; i++)
            {
                if (i >= 3)
                {
                    // Token dairelerinin baskılı ikonu yok: adı yazılır (Refresh'te doldurulur).
                    var label = Ui.Text("Token", Root, "", 22, new Color(0.95f, 0.85f, 0.6f), TextAnchor.MiddleCenter, FontStyle.Bold);
                    Place(label.rectTransform, cx[i] - 72, 830, 144, 60);
                    label.raycastTarget = false;
                    _statusLabels[i] = label;
                    // Tokenin ikonu (varsa adın yerine gösterilir).
                    var icon = Ui.Raw("Token İkonu", Root, null);
                    Place(icon.rectTransform, cx[i] - 62, 813, 124, 124);
                    icon.raycastTarget = false;
                    icon.enabled = false;
                    _statusIcons[i] = icon;
                }
                var dim = Ui.Image("Soluk", Root, new Color(0.08f, 0.07f, 0.1f, 0.7f));
                Place(dim.rectTransform, cx[i] - 72, 803, 144, 144);
                dim.raycastTarget = false;
                _statusDim[i] = dim;
                var t = Ui.Text("Sayı", Root, "", 30, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                var shadow = t.gameObject.AddComponent<Outline>();
                shadow.effectColor = Color.black;
                Place(t.rectTransform, cx[i] + 10, 890, 80, 60);
                _statusCounts[i] = t;
                // Alt + imleç: efektin adı ve ne işe yaradığı büyük gösterilir.
                var hit = Ui.Image("Efekt Alanı", Root, new Color(0, 0, 0, 0));
                Place(hit.rectTransform, cx[i] - 72, 803, 144, 144);
                int slotIndex = i;
                hit.gameObject.AddComponent<ZoomSource>().BuildDetail = layer => BuildStatusDetail(layer, _slotStatus[slotIndex]);
            }

        }

        /// <summary>
        /// Cam görünümünde kutuya ince altın kenar çizer ve içindeki yazılara kontur + gölge ekler.
        /// Kenar Outline ile değil dört ince şeritle çizilir: saydam dolguda Outline dolgunun kopyalarını
        /// basıp kutunun içini boyar. Cam görünümü yoksa hiçbir şey yapmaz (null döner).
        /// </summary>
        private Image[] GlassBox(Image box)
        {
            if (!_glass) return null;
            foreach (var t in box.GetComponentsInChildren<Text>(true))
            {
                var o = t.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(0, 0, 0, 0.9f);
                o.effectDistance = new Vector2(2, -2);
                var sh = t.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0, 0, 0, 0.6f);
                sh.effectDistance = new Vector2(3, -3);
            }
            var edges = new Image[4];
            for (int e = 0; e < 4; e++)
            {
                var img = Ui.Image("Kenar", box.transform, GlassEdge);
                img.raycastTarget = false;
                edges[e] = img;
            }
            SetEdges(edges, GlassEdge, GlassEdgeWidth);
            return edges;
        }

        /// <summary>Kenar şeritlerini (üst, alt, sol, sağ) verilen renk ve kalınlıkta kutunun iç kenarına yerleştirir.</summary>
        private static void SetEdges(Image[] edges, Color color, float width)
        {
            if (edges == null) return;
            for (int e = 0; e < 4; e++)
            {
                var rt = edges[e].rectTransform;
                bool horizontal = e < 2;
                rt.anchorMin = new Vector2(e == 3 ? 1 : 0, e == 0 ? 1 : 0);
                rt.anchorMax = new Vector2(e == 2 ? 0 : 1, e == 1 ? 0 : 1);
                rt.pivot = new Vector2(e == 3 ? 1 : 0, e == 0 ? 1 : 0);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = horizontal ? new Vector2(0, width) : new Vector2(width, 0);
                edges[e].color = color;
            }
        }

        /// <summary>Kahraman tokeninin ikonu (yoksa null; o zaman adı yazılır).</summary>
        private Texture TokenIcon(StatusType s)
        {
            switch (s)
            {
                case StatusType.Koruma: return _assets.tokenKoruma;
                case StatusType.Ates: return _assets.tokenAtes;
                case StatusType.BuyuCemberi: return _assets.tokenBuyuCemberi;
                case StatusType.Kervan: return _assets.tokenKervan;
                case StatusType.Su: return _assets.tokenSu;
                case StatusType.Kasirga: return _assets.tokenKasirga;
                case StatusType.Zehir: return _assets.iconPoison;
                case StatusType.Sersemletme: return _assets.iconStun;
                case StatusType.Kalkan: return _assets.iconShield;
                default: return null;
            }
        }

        /// <summary>Efektin ne işe yaradığı (Alt ile büyütmede gösterilir).</summary>
        public static string StatusDescription(StatusType s)
        {
            switch (s)
            {
                case StatusType.Zehir: return "Olumsuz efekt: tur başında hasar verir (kalkanı deler), her tur 1 azalır.";
                case StatusType.Sersemletme: return "Olumsuz efekt: bir sonraki zar aşamasında 1 atış hakkın eksik olur.";
                case StatusType.Kalkan: return "Gelen hasarı emer.";
                case StatusType.Koruma: return "Token: savunma kartı yerine harcanır, gelen saldırının yarısını engeller (yukarı yuvarlanır).";
                case StatusType.Ates: return $"Token: {MatchController.FireThreshold} ve üstü hasarlı saldırında harcanırsa rakip savunma zarı atamaz.";
                case StatusType.BuyuCemberi: return "Token: saldırırken harcanır, saldırıya +4 hasar ekler.";
                case StatusType.Kervan: return "Token: el sınırını 1 artırır, sınırsız birikir.";
                case StatusType.Su: return "Token: her Ön Fazda 2 can kazandırır. En fazla 3 tane tutulur.";
                case StatusType.Kasirga: return $"Olumsuz efekt: her {MatchController.KasirgaPerHandLimit} Kasırga el sınırını 1 düşürür.";
                default: return "";
            }
        }

        /// <summary>Alt ile büyütmede gösterilen efekt paneli: ikon, ad, sayı ve açıklama.</summary>
        private RectTransform BuildStatusDetail(Transform layer, StatusType? status)
        {
            if (status == null) return null;
            var st = status.Value;
            var panel = Ui.Image("Efekt Bilgisi", layer, Color.white);
            MenuStyle.Panel(panel, false);
            var rt = panel.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(820, 320);
            var icon = Ui.Raw("İkon", rt, TokenIcon(st));
            icon.rectTransform.PlaceTopLeft(50, 50, 220, 220);
            icon.enabled = icon.texture != null;
            int n = _player.Status(st);
            var name = MenuStyle.Label(Ui.Text("Ad", rt, $"{MatchController.StatusName(st)}  ×{n}", 52, MenuStyle.Gold, TextAnchor.MiddleLeft), MenuStyle.Gold);
            name.rectTransform.PlaceTopLeft(300, 45, 480, 70);
            var desc = Ui.Text("Açıklama", rt, StatusDescription(st), 32, MenuStyle.Cream, TextAnchor.UpperLeft);
            desc.rectTransform.PlaceTopLeft(300, 125, 480, 160);
            return rt;
        }

        /// <summary>
        /// Eldeki kart sayısı kadar kapalı kart arkasını yelpaze gibi dizer (en fazla MaxHandBacks),
        /// sağ altına da sayıyı yazar. Sayı değişmedikçe yeniden kurulmaz.
        /// </summary>
        private void RefreshHand(int n)
        {
            if (n == _shownHand) return;
            _shownHand = n;
            for (int i = _handRow.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(_handRow.GetChild(i).gameObject);
            _handCount.text = n > 0 ? $"×{n}" : "Elde kart yok";
            int shown = Mathf.Min(n, MaxHandBacks);
            if (shown == 0) return;
            const float cardH = 130f, cardW = cardH * 5f / 7f, rowW = 260f; // sağdaki sayıya yer kalsın
            float step = shown > 1 ? Mathf.Min(cardW * 0.7f, (rowW - cardW) / (shown - 1)) : 0f;
            for (int i = 0; i < shown; i++)
            {
                var back = Ui.Raw("Kart Arkası", _handRow, _assets.cardBack);
                back.raycastTarget = false;
                var rt = back.rectTransform;
                rt.PlaceTopLeft((i * step) * S, 10f * S, cardW * S, cardH * S);
                // Hafif yelpaze: ortadaki dik, kenarlara doğru eğik.
                float t = shown > 1 ? i / (float)(shown - 1) - 0.5f : 0f;
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition += new Vector2(cardW * 0.5f * S, -cardH * S);
                rt.localRotation = Quaternion.Euler(0, 0, -t * 16f);
                back.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);
            }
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
            // Eldeki kart sayısı herkese açık bilgidir: rakibinki de görünsün.
            _player = p;
            _name.text = p.Name;
            RefreshHand(p.Hand.Count);
            _hp.text = $"{p.Hp}";
            _energy.text = $"{p.Energy}";

            string bonus = "";
            if (p.NextAttackBonus > 0) bonus += $"Sonraki saldırı +{p.NextAttackBonus}\n";
            if (p.PermanentDamageBonus > 0) bonus += $"Kalıcı hasar +{p.PermanentDamageBonus}\n";
            if (p.PermanentBlockBonus > 0) bonus += $"Kalıcı engel +{p.PermanentBlockBonus}\n";
            if (p.BonusRollsThisTurn > 0) bonus += $"Ek atış +{p.BonusRollsThisTurn}";
            for (int i = 0; i < 3; i++)
            {
                int n = p.Status(FixedStatuses[i]);
                _slotStatus[i] = FixedStatuses[i];
                _statusCounts[i].text = n > 0 ? n.ToString() : "";
                _statusDim[i].enabled = n == 0;
            }
            // Son üç daire: sahip olunan diğer efektler sırayla; sığmayanlar bonus yazısına eklenir.
            int slot = 3;
            foreach (var st in ExtraStatuses)
            {
                int n = p.Status(st);
                if (n <= 0) continue;
                if (slot < 6)
                {
                    var tex = TokenIcon(st);
                    _statusIcons[slot].texture = tex;
                    _statusIcons[slot].enabled = tex != null;
                    _statusLabels[slot].text = tex != null ? "" : MatchController.StatusName(st);
                    _statusCounts[slot].text = n.ToString();
                    _slotStatus[slot] = st;
                    _statusDim[slot].enabled = false;
                    slot++;
                }
                else bonus += $"\n{MatchController.StatusName(st)} {n}";
            }
            for (; slot < 6; slot++)
            {
                _statusLabels[slot].text = "";
                _statusIcons[slot].enabled = false;
                _slotStatus[slot] = null;
                _statusCounts[slot].text = "";
                _statusDim[slot].enabled = true;
            }
            int limit = MatchController.HandLimitOf(p);
            if (limit != p.Hero.HandLimit) bonus += $"\nEl sınırı {limit}";
            _bonus.text = bonus.Trim();

            if (_passiveBack != null)
            {
                bool nudge = match.CanNudgeDice(p);
                if (_glass)
                    SetEdges(_passiveEdges, nudge ? new Color(0.85f, 0.7f, 1f) : GlassEdge, nudge ? GlassEdgeWidthState : GlassEdgeWidth);
                else
                    _passiveBack.color = nudge ? new Color(1f, 0.9f, 1f) : new Color(0.86f, 0.8f, 0.95f);
            }

            bool isActive = match.Active == p && match.Phase != Phase.GameOver;
            // Sıra göstergesi artık masada (oyuncunun masa yarısının çevresi); tahta çerçevesi boyanmaz.
            _activeFrame.color = new Color(0, 0, 0, 0);

            bool battle = match.Phase == Phase.Battle;
            var available = isActive && battle && match.BattleStep == BattleStep.Ability && !match.InResponse ? match.AvailableAbilities() : null;
            bool showDice = isActive && battle && match.Dice.HasRolled;
            var result = showDice ? match.CurrentResult : default;
            for (int i = 0; i < _abilityButtons.Length; i++)
            {
                bool selectable = available != null && available.Contains(i);
                bool met = showDice && p.Hero.Abilities[i].IsMet(result);
                _abilityButtons[i].interactable = selectable;
                if (_glass)
                {
                    // Cam görünümünde dolgu sabit; durum yalnızca kenar rengiyle (turuncu / yeşil) gösterilir.
                    if (selectable) SetEdges(_abilityEdges[i], new Color(1f, 0.6f, 0.1f), GlassEdgeWidthState);
                    else if (met) SetEdges(_abilityEdges[i], new Color(0.4f, 0.8f, 0.3f), GlassEdgeWidthState);
                    else SetEdges(_abilityEdges[i], GlassEdge, GlassEdgeWidth);
                    continue;
                }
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
