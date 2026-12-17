using UnityEngine;
using UnityEngine.UI;
using ZarDuello.Core;

namespace ZarDuello.Game
{
    /// <summary>
    /// Masadaki bir kart yuvası (deste ya da atılan kartlar): yuva zemini, kart sayısına göre
    /// yükselen bir kart yığını ve yığının üstünde kart arkası (deste) ya da en üstteki kart (atılan).
    /// </summary>
    public sealed class CardPileView
    {
        private const float CardThickness = 0.012f;

        private readonly bool _faceUp;
        private readonly GameAssets _assets;
        private readonly Transform _stack;
        private readonly RectTransform _top;
        private readonly Text _label;
        private readonly string _title;
        private int _count = -1;

        /// <summary>Yuvanın masadaki kökü (hotseat'te taraf değişince taşınır).</summary>
        public Transform Root { get; }
        private CardDef _topCard;

        public CardPileView(Transform table, GameAssets assets, Vector3 center, string title, bool faceUp, Camera cam)
        {
            _assets = assets;
            _faceUp = faceUp;
            var size = BoardLayout.PileSize;
            var root = new GameObject($"Yuva {title}").transform;
            root.SetParent(table, false);
            root.localPosition = center;
            Root = root;

            // Yuva zemini: kartın biraz dışına taşan koyu çerçeve.
            var slot = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slot.name = "Yuva Zemini";
            Object.Destroy(slot.GetComponent<Collider>());
            slot.transform.SetParent(root, false);
            slot.transform.localPosition = new Vector3(0, 0.005f, 0);
            slot.transform.localScale = new Vector3(size.x + 0.14f, 0.01f, size.y + 0.14f);
            slot.GetComponent<MeshRenderer>().sharedMaterial = BoardLayout.Tinted(assets.woodMaterial, new Color(0.12f, 0.09f, 0.07f));

            // Kart yığını: yüksekliği kart sayısına göre ölçeklenen ince kutu.
            var stack = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stack.name = "Yığın";
            Object.Destroy(stack.GetComponent<Collider>());
            stack.transform.SetParent(root, false);
            stack.GetComponent<MeshRenderer>().sharedMaterial = BoardLayout.Tinted(assets.woodMaterial, new Color(0.9f, 0.87f, 0.78f));
            _stack = stack.transform;

            // Yığının üstündeki kart yüzü ve altındaki başlık/sayı (yatık World Space Canvas).
            var canvas = BoardLayout.WorldCanvas("Kart Yüzü", root, new Vector2(750, 1050), size.x, 0.02f, cam);
            _top = (RectTransform)canvas.transform;
            // Yuvanın altında başlık ve kart sayısı.
            var labelCanvas = BoardLayout.WorldCanvas("Yuva Etiketi", root, new Vector2(300, 60), size.x * 1.2f, 0.012f, cam);
            labelCanvas.transform.localPosition = new Vector3(0, 0.012f, -size.y * 0.5f - 0.22f);
            _label = Ui.Text("Başlık", labelCanvas.transform, "", 34, Ui.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            _label.rectTransform.Stretch();
            _title = title;
        }

        /// <summary>Kart sayısını ve (atılanlar için) en üstteki kartı gösterir.</summary>
        public void Set(int count, CardDef topCard)
        {
            if (count == _count && topCard == _topCard) return;
            _count = count;
            _topCard = topCard;

            float h = Mathf.Max(0.001f, count * CardThickness);
            _stack.gameObject.SetActive(count > 0);
            _stack.localScale = new Vector3(BoardLayout.PileSize.x, h, BoardLayout.PileSize.y);
            _stack.localPosition = new Vector3(0, 0.01f + h * 0.5f, 0);
            _label.text = $"{_title}: {count}";

            // Üstteki kart görselini yeniden kur.
            foreach (Transform c in _top) Object.Destroy(c.gameObject);
            _top.localPosition = new Vector3(0, 0.012f + h, 0);
            _top.gameObject.SetActive(count > 0);
            if (count == 0) return;
            if (_faceUp && topCard != null)
            {
                var v = HandView.BuildCardVisual(_top, _assets, topCard);
                v.Stretch();
            }
            else
            {
                var back = Ui.Raw("Kart Arkası", _top, _assets.cardBack);
                back.rectTransform.Stretch();
                back.raycastTarget = false;
            }
        }
    }
}
