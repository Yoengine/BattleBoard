using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ZarDuello.Game
{
    /// <summary>Alt ile büyütülebilen arayüz öğesi (kart görseli, yetenek kutusu).</summary>
    public sealed class ZoomSource : MonoBehaviour
    {
        /// <summary>
        /// Doluysa öğenin kopyası yerine bu bilgi paneli gösterilir (ör. durum efekti: ikon, ad, açıklama).
        /// Verilen ebeveynin altına paneli kurup döndürür; gösterilecek bir şey yoksa null.
        /// </summary>
        public System.Func<Transform, RectTransform> BuildDetail;
    }

    /// <summary>
    /// Alt basılıyken imlecin altındaki kartı ya da yetenek kutusunu ekranın ortasında büyük gösterir.
    /// Eldeki kartlarda, atılan yığınının üstündeki açık kartta ve iki panodaki yetenek kutularında çalışır.
    /// Öğenin bir kopyası üst katmandaki bir canvas'a konur; kopya tıklanmaz.
    /// </summary>
    public sealed class CardZoomView : MonoBehaviour
    {
        private const float TargetHeight = 760f; // büyütülmüş öğenin ekrandaki yüksekliği (1080 referansında)

        private RectTransform _layer;
        private ZoomSource _current;
        private GameObject _copy;
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();
        private PointerEventData _pointer;
        private EventSystem _pointerOwner;

        public static CardZoomView Create()
        {
            var canvas = Ui.CreateCanvas("Kart Büyüteci", 200);
            canvas.GetComponent<GraphicRaycaster>().enabled = false; // kopya tıklamaları engellemesin
            var view = canvas.gameObject.AddComponent<CardZoomView>();
            view._layer = (RectTransform)canvas.transform;
            return view;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            bool alt = kb != null && (kb.leftAltKey.isPressed || kb.rightAltKey.isPressed);
            Show(alt ? FindUnderPointer() : null);
        }

        private ZoomSource FindUnderPointer()
        {
            var es = EventSystem.current;
            var mouse = Mouse.current;
            if (es == null || mouse == null) return null;
            if (_pointer == null || _pointerOwner != es) { _pointer = new PointerEventData(es); _pointerOwner = es; }
            _pointer.position = mouse.position.ReadValue();
            _hits.Clear();
            es.RaycastAll(_pointer, _hits);
            foreach (var h in _hits)
            {
                if (h.gameObject == null) continue;
                var src = h.gameObject.GetComponentInParent<ZoomSource>();
                if (src != null) return src;
            }
            return null;
        }

        private void Show(ZoomSource src)
        {
            if (src == _current && (src == null || _copy != null)) return;
            if (_copy != null) Destroy(_copy);
            _copy = null;
            _current = src;
            if (src == null) return;

            if (src.BuildDetail != null)
            {
                var detail = src.BuildDetail(_layer);
                if (detail != null)
                {
                    _copy = detail.gameObject;
                    var g = _copy.AddComponent<CanvasGroup>();
                    g.interactable = false;
                    g.blocksRaycasts = false;
                    detail.SetAsLastSibling();
                }
                return;
            }

            var srcRt = (RectTransform)src.transform;
            _copy = Instantiate(src.gameObject, _layer, false);
            _copy.name = "Büyütülmüş";
            Destroy(_copy.GetComponent<ZoomSource>());
            var group = _copy.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            var rt = (RectTransform)_copy.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.localRotation = Quaternion.identity;
            var size = srcRt.rect.size;
            rt.sizeDelta = size;
            float k = size.y > 0 ? TargetHeight / size.y : 1f;
            // Çok geniş öğeler ekrana sığsın.
            if (size.x * k > 1500f) k = 1500f / size.x;
            // Ölçek yerine boyutlar ve yazı puntoları büyütülür: yazılar bulanıklaşmaz.
            rt.localScale = Vector3.one;
            rt.sizeDelta = size * k;
            Flatten(rt, k);
            rt.SetAsLastSibling();
        }

        /// <summary>
        /// rt'nin çocuklarını k kat büyütür (konum, boyut, punto, gölge mesafesi) ve çocuk ölçeklerini 1'e çeker.
        /// </summary>
        private static void Flatten(RectTransform rt, float k)
        {
            Scale(rt.gameObject, k);
            foreach (Transform t in rt)
            {
                if (!(t is RectTransform c)) continue;
                float kk = k * c.localScale.x;
                c.anchoredPosition *= k;
                c.sizeDelta *= kk;
                c.localScale = Vector3.one;
                Flatten(c, kk);
            }
        }

        private static void Scale(GameObject go, float k)
        {
            var text = go.GetComponent<Text>();
            if (text != null)
            {
                text.fontSize = Mathf.Clamp(Mathf.RoundToInt(text.fontSize * k), 1, 300);
                text.resizeTextMinSize = Mathf.Clamp(Mathf.RoundToInt(text.resizeTextMinSize * k), 1, 300);
                text.resizeTextMaxSize = Mathf.Clamp(Mathf.RoundToInt(text.resizeTextMaxSize * k), 1, 300);
            }
            foreach (var sh in go.GetComponents<Shadow>()) sh.effectDistance *= k; // Outline da Shadow'dur
        }
    }
}
