using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ZarDuello.Core;

namespace ZarDuello.Game
{
    /// <summary>Üst bilgi şeridi, aşama listesi, eylem düğmeleri, olay günlüğü ve kaplamalar.</summary>
    public sealed class HudView
    {
        public Button Primary { get; }
        public Button Secondary { get; }
        public Button MenuButton { get; }

        private readonly Text _banner, _hint, _combo, _log;
        private readonly Text[] _phaseLabels;
        private readonly Phase[] _phaseOrder = PhaseInfo.TurnOrder;
        private readonly Queue<string> _logLines = new Queue<string>();
        private readonly RectTransform _overlay;
        private readonly Text _overlayTitle, _overlayBody;
        private readonly Button _overlayA, _overlayB;
        private Action _onA, _onB;
        private readonly Text _toast;
        private float _toastTime;
        private readonly RectTransform _choice;
        private readonly Text _choiceTitle;
        private readonly List<Button> _choiceButtons = new List<Button>();
        private readonly Button _choiceCancel;
        private Action _onCancel;

        public bool OverlayOpen => _overlay.gameObject.activeSelf;
        /// <summary>Kart hedefi seçtiren panel açık mı?</summary>
        public bool ChoiceOpen => _choice.gameObject.activeSelf;

        public HudView(Transform canvas)
        {
            // Üst şerit
            var bannerBg = Ui.Image("Şerit", canvas, Ui.Dark);
            bannerBg.rectTransform.Anchor(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(120, -16), new Vector2(760, 92));
            bannerBg.gameObject.AddComponent<Outline>().effectColor = Ui.Gold;
            _banner = Ui.Text("Başlık", bannerBg.transform, "", 34, Ui.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            _banner.rectTransform.PlaceTopLeft(10, 6, 740, 46);
            _hint = Ui.Text("İpucu", bannerBg.transform, "", 22, new Color(0.85f, 0.85f, 0.9f));
            _hint.rectTransform.PlaceTopLeft(10, 52, 740, 34);

            // Sağ sütun
            var side = Ui.Image("Sağ Panel", canvas, Ui.Dark);
            // Üstten sabit, alttan elin (ve "Fedayı Geri Al" düğmesinin) hemen üstünde biter:
            // ekran oranı ne olursa olsun kartların üstüne binmez.
            var srt = side.rectTransform;
            srt.anchorMin = new Vector2(1, 0);
            srt.anchorMax = new Vector2(1, 1);
            srt.pivot = new Vector2(1, 1);
            srt.offsetMin = new Vector2(-16 - 380, HandView.TopY + 24);
            srt.offsetMax = new Vector2(-16, -16);
            side.gameObject.AddComponent<Outline>().effectColor = Ui.Gold;

            MenuButton = Ui.Button("Menü", side.transform, "Menü", null, 18);
            MenuButton.GetComponent<RectTransform>().PlaceTopLeft(262, 10, 100, 32);

            var phaseTitle = Ui.Text("Aşamalar", side.transform, "TUR AKIŞI", 22, Ui.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            phaseTitle.rectTransform.PlaceTopLeft(18, 10, 340, 30);
            _phaseLabels = new Text[_phaseOrder.Length];
            for (int i = 0; i < _phaseOrder.Length; i++)
            {
                // 7 aşama: satırlar sıkışık tutulur, kombinasyon metni altta kalsın.
                var t = Ui.Text($"Aşama {i}", side.transform, PhaseInfo.Name(_phaseOrder[i]), 20, Color.gray, TextAnchor.MiddleLeft);
                t.rectTransform.PlaceTopLeft(26, 42 + i * 26, 340, 26);
                _phaseLabels[i] = t;
            }

            _combo = Ui.Text("Kombinasyon", side.transform, "", 22, new Color(0.95f, 0.9f, 0.7f), TextAnchor.UpperLeft);
            _combo.rectTransform.PlaceTopLeft(18, 230, 344, 62);

            Primary = Ui.Button("Ana Düğme", side.transform, "", null, 26);
            Primary.GetComponent<RectTransform>().PlaceTopLeft(18, 298, 344, 60);
            Secondary = Ui.Button("İkinci Düğme", side.transform, "", null, 22);
            Secondary.GetComponent<RectTransform>().PlaceTopLeft(18, 366, 344, 48);

            var logTitle = Ui.Text("Günlük Başlık", side.transform, "OLAYLAR", 20, Ui.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            logTitle.rectTransform.PlaceTopLeft(18, 426, 340, 26);
            // Günlük alttan büyür; taşan eski satırlar maskelenir.
            var logMask = Ui.Rect("Günlük Maske", side.transform);
            // Günlük, panelin kalan yüksekliğini doldurur.
            logMask.anchorMin = Vector2.zero;
            logMask.anchorMax = Vector2.one;
            logMask.pivot = new Vector2(0.5f, 0.5f);
            logMask.offsetMin = new Vector2(18, 10);
            logMask.offsetMax = new Vector2(-18, -454);
            logMask.gameObject.AddComponent<RectMask2D>();
            _log = Ui.Text("Günlük", logMask, "", 17, new Color(0.85f, 0.85f, 0.85f), TextAnchor.LowerLeft);
            _log.resizeTextForBestFit = false;
            _log.verticalOverflow = VerticalWrapMode.Overflow;
            _log.rectTransform.Stretch();

            // Bildirim
            _toast = Ui.Text("Bildirim", canvas, "", 40, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            _toast.rectTransform.Anchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(120, 140), new Vector2(900, 80));
            _toast.gameObject.AddComponent<Outline>().effectColor = Color.black;
            _toast.resizeTextForBestFit = false;

            // Tam ekran kaplama (sıra devri, oyun sonu)
            var ov = Ui.Image("Kaplama", canvas, new Color(0.02f, 0.02f, 0.03f, 0.94f));
            ov.rectTransform.Stretch();
            _overlay = ov.rectTransform;
            var box = Ui.Image("Kutu", ov.transform, Ui.Dark);
            box.rectTransform.Anchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 360));
            box.gameObject.AddComponent<Outline>().effectColor = Ui.Gold;
            _overlayTitle = Ui.Text("Başlık", box.transform, "", 54, Ui.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            _overlayTitle.rectTransform.PlaceTopLeft(20, 24, 720, 80);
            _overlayBody = Ui.Text("Metin", box.transform, "", 28, Color.white);
            _overlayBody.rectTransform.PlaceTopLeft(20, 110, 720, 120);
            _overlayA = Ui.Button("A", box.transform, "", () => _onA?.Invoke(), 28);
            _overlayB = Ui.Button("B", box.transform, "", () => _onB?.Invoke(), 28);
            _overlay.gameObject.SetActive(false);

            // Seçim paneli (kart hedefi: zar, yüz, oyuncu, efekt). Zarlar görünsün diye tam ekran değil.
            var ch = Ui.Image("Seçim", canvas, Ui.Dark);
            ch.rectTransform.Anchor(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(120, -120), new Vector2(760, 330));
            ch.gameObject.AddComponent<Outline>().effectColor = Ui.Gold;
            _choice = ch.rectTransform;
            _choiceTitle = Ui.Text("Başlık", ch.transform, "", 28, Ui.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            _choiceTitle.rectTransform.PlaceTopLeft(16, 10, 728, 48);
            _choiceCancel = Ui.Button("Vazgeç", ch.transform, "Vazgeç", () => _onCancel?.Invoke(), 22);
            _choiceCancel.GetComponent<RectTransform>().PlaceTopLeft(580, 272, 164, 44);
            _choice.gameObject.SetActive(false);
        }

        /// <summary>
        /// Seçenek düğmeleri gösterir (en çok 12, üç sütun). Seçilen düğmenin eylemi çağrılır;
        /// panel kapanmaz, akışı yöneten taraf bir sonraki soruyu sorar ya da HideChoice der.
        /// </summary>
        public void ShowChoice(string title, IList<(string Label, Action OnClick)> options, Action onCancel)
        {
            _choiceTitle.text = title;
            _onCancel = onCancel;
            while (_choiceButtons.Count < options.Count)
                _choiceButtons.Add(Ui.Button($"Seçenek {_choiceButtons.Count}", _choice, "", null, 22));
            for (int i = 0; i < _choiceButtons.Count; i++)
            {
                var b = _choiceButtons[i];
                bool on = i < options.Count;
                b.gameObject.SetActive(on);
                if (!on) continue;
                b.SetLabel(options[i].Label);
                b.onClick.RemoveAllListeners();
                var act = options[i].OnClick;
                b.onClick.AddListener(() => act());
                int col = i % 3, row = i / 3;
                b.GetComponent<RectTransform>().PlaceTopLeft(16 + col * 246, 66 + row * 50, 236, 44);
            }
            _choice.gameObject.SetActive(true);
            _choice.SetAsLastSibling();
        }

        public void HideChoice() => _choice.gameObject.SetActive(false);

        public void SetBanner(string title, string hint)
        {
            _banner.text = title;
            _hint.text = hint;
        }

        public void SetPhase(Phase p)
        {
            for (int i = 0; i < _phaseOrder.Length; i++)
            {
                bool cur = _phaseOrder[i] == p;
                _phaseLabels[i].color = cur ? Ui.Gold : new Color(0.55f, 0.55f, 0.6f);
                _phaseLabels[i].fontStyle = cur ? FontStyle.Bold : FontStyle.Normal;
                _phaseLabels[i].text = (cur ? "» " : "   ") + PhaseInfo.Name(_phaseOrder[i]);
            }
        }

        public void SetCombo(string text) => _combo.text = text;

        public void SetButtons(string primary, bool primaryOn, string secondary, bool secondaryOn)
        {
            Primary.gameObject.SetActive(primary != null);
            if (primary != null) { Primary.SetLabel(primary); Primary.interactable = primaryOn; }
            Secondary.gameObject.SetActive(secondary != null);
            if (secondary != null) { Secondary.SetLabel(secondary); Secondary.interactable = secondaryOn; }
        }

        public void AddLog(string line)
        {
            _logLines.Enqueue(line);
            while (_logLines.Count > 11) _logLines.Dequeue();
            _log.text = string.Join("\n", _logLines);
        }

        public void Toast(string text, Color color)
        {
            _toast.text = text;
            _toast.color = color;
            _toastTime = 1.6f;
        }

        public void ShowOverlay(string title, string body, string a, Action onA, string b = null, Action onB = null)
        {
            _overlayTitle.text = title;
            _overlayBody.text = body;
            _onA = onA; _onB = onB;
            _overlayA.SetLabel(a);
            bool two = b != null;
            _overlayB.gameObject.SetActive(two);
            if (two) _overlayB.SetLabel(b);
            _overlayA.GetComponent<RectTransform>().PlaceTopLeft(two ? 60 : 230, 260, 300, 70);
            _overlayB.GetComponent<RectTransform>().PlaceTopLeft(400, 260, 300, 70);
            _overlay.gameObject.SetActive(true);
            _overlay.SetAsLastSibling();
        }

        public void HideOverlay() => _overlay.gameObject.SetActive(false);

        public void Tick(float dt)
        {
            if (_toastTime <= 0) return;
            _toastTime -= dt;
            var c = _toast.color;
            c.a = Mathf.Clamp01(_toastTime * 1.5f);
            _toast.color = c;
            if (_toastTime <= 0) _toast.text = "";
        }
    }
}
