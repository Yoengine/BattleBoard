using UnityEngine;
using UnityEngine.UI;

namespace ZarDuello.Game
{
    /// <summary>
    /// Masa düzeni: masa ortadan bir şeritle ikiye ayrılır, zar tepsisi şeridin ortasındadır.
    /// Her oyuncunun kendi yarısında dikdörtgen bir oyuncu panosu ve yanında deste / atılan kart yuvaları vardır.
    /// 1. oyuncu (indeks 0) kameraya yakın yarıda, 2. oyuncu karşı yarıda oturur.
    ///
    ///   z+  ┌──────────────────────────────┐
    ///       │ [ 2. oyuncu panosu ] [D][A]  │   karşı yarı
    ///       ├══════ şerit + zar tepsisi ═══┤   z = 0
    ///       │ [ 1. oyuncu panosu ] [D][A]  │   yakın yarı
    ///   z-  └──────────────────────────────┘
    /// </summary>
    public static class BoardLayout
    {
        /// <summary>Ortadaki şeridin yarı derinliği (zar tepsisi bunun içine sığar).</summary>
        public const float StripHalfDepth = 1.85f;
        /// <summary>Oyuncu panosu (player_board.png 2:1 oranında).</summary>
        // Deste/atılan kutuları panodan çıkarıldı: genişlik 7.6 * 1720/2048, sol kenar aynı yerde (-8.3).
        public static readonly Vector2 BoardSize = new Vector2(7.6f * PlayerPanelView.DesignWidth / 2048f, 3.8f);
        /// <summary>Panonun masadaki x konumu (panolar solda; sağ taraf HUD'un altında kalır).</summary>
        public static readonly float BoardX = -8.3f + BoardSize.x * 0.5f;
        /// <summary>Kart yuvası boyutu (poker oranı 5:7).</summary>
        public static readonly Vector2 PileSize = new Vector2(1.05f, 1.47f);

        /// <summary>Zar tepsisinin merkezi ve boyutu.</summary>
        public static readonly Vector3 TrayCenter = new Vector3(0.6f, 0f, 0f);
        public static readonly Vector2 TraySize = new Vector2(6.6f, 3.2f);

        /// <summary>Oyuncunun masadaki yönü: yakın yarı -1, karşı yarı +1.</summary>
        public static float SideSign(int playerIndex) => playerIndex == 0 ? -1f : 1f;

        public static Vector3 BoardCenter(int playerIndex)
            => new Vector3(BoardX, 0f, SideSign(playerIndex) * (StripHalfDepth + 0.3f + BoardSize.y * 0.5f));

        /// <summary>
        /// Deste (0) ve atılan (1) yuvalarının merkezi: panonun hemen sağında, üst üste (deste üstte).
        /// Böylece el büyüyünce ekrandaki kartlar yığınları kapatmaz.
        /// </summary>
        public static Vector3 PileCenter(int playerIndex, int slot)
        {
            var b = BoardCenter(playerIndex);
            float x = BoardX + BoardSize.x * 0.5f + 0.35f + PileSize.x * 0.5f;
            float dz = PileSize.y * 0.5f + 0.25f; // aradaki boşlukta üstteki yığının etiketi durur
            return new Vector3(x, 0f, b.z + (slot == 0 ? dz : -dz));
        }

        /// <summary>
        /// Oyuncu panosunu kurar: ahşap bir taban ve üzerinde yatık duran dünya uzayı (World Space) Canvas.
        /// Dönen Canvas'a PlayerPanelView yerleştirilir; yetenek düğmeleri kamera ışınıyla tıklanabilir.
        /// </summary>
        public static RectTransform BuildBoard(Transform table, GameAssets assets, int playerIndex, Camera cam)
        {
            var center = BoardCenter(playerIndex);
            var root = new GameObject($"Oyuncu Panosu {playerIndex + 1}").transform;
            root.SetParent(table, false);
            root.localPosition = center;

            // Ahşap taban (panonun çerçevesi gibi biraz taşar).
            var baseBox = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseBox.name = "Taban";
            baseBox.transform.SetParent(root, false);
            baseBox.transform.localPosition = new Vector3(0, 0.04f, 0);
            baseBox.transform.localScale = new Vector3(BoardSize.x + 0.25f, 0.08f, BoardSize.y + 0.25f);
            baseBox.GetComponent<MeshRenderer>().sharedMaterial = assets.woodMaterial;
            baseBox.layer = 2; // zar tıklamalarını engellemesin

            var canvas = WorldCanvas("Pano Canvas", root, new Vector2(PlayerPanelView.CanvasWidth, PlayerPanelView.Width / 2f),
                BoardSize.x, 0.085f, cam);
            return (RectTransform)canvas.transform;
        }

        /// <summary>Masaya yatık, yukarı bakan World Space Canvas. size: tasarım pikseli, worldWidth: metre.</summary>
        public static Canvas WorldCanvas(string name, Transform parent, Vector2 size, float worldWidth, float height, Camera cam)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.layer = 5; // UI
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = cam;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 2f; // yazılar keskin görünsün
            go.AddComponent<GraphicRaycaster>();

            var rt = (RectTransform)go.transform;
            rt.sizeDelta = size;
            float k = worldWidth / size.x;
            rt.localScale = new Vector3(k, k, k);
            rt.localPosition = new Vector3(0, height, 0);
            rt.localRotation = Quaternion.Euler(90f, 0f, 0f); // yüzü yukarı, üst kenarı karşı tarafa
            return canvas;
        }

        /// <summary>Şeridin ve orta çizginin görselleri (masa kurulurken çağrılır).</summary>
        public static void BuildStrip(Transform table, GameAssets assets, Vector2 tableSize)
        {
            var strip = Quad("Orta Şerit", table, assets, new Vector3(0, 0.003f, 0), new Vector2(tableSize.x, StripHalfDepth * 2f),
                new Color(0.06f, 0.2f, 0.15f));
            strip.layer = 2;
            // Şeridin iki kenarında ince altın çizgiler.
            foreach (float z in new[] { -StripHalfDepth, StripHalfDepth })
                Quad("Şerit Çizgisi", table, assets, new Vector3(0, 0.006f, z), new Vector2(tableSize.x, 0.06f),
                    new Color(0.83f, 0.69f, 0.22f)).layer = 2;
        }

        /// <summary>
        /// Oyuncunun masa yarısını (orta şeritten masa kenarına kadar, açık yeşil keçe) kahraman desenine boyar.
        /// Orta şerit ve zar tepsisi üstte kaldığı için değişmez. Yalnızca maç sahnesinde çağrılır.
        /// </summary>
        public static GameObject BuildHeroZone(Transform table, GameAssets assets, int playerIndex, Texture2D pattern, Vector2 tableSize)
        {
            if (pattern == null) return null;
            float depth = tableSize.y * 0.5f - StripHalfDepth;
            float z = SideSign(playerIndex) * (StripHalfDepth + depth * 0.5f);
            var q = Quad($"Kahraman Zemini {playerIndex + 1}", table, assets, new Vector3(0, 0.0015f, z), new Vector2(tableSize.x, depth), Color.white);
            q.layer = 2;
            var m = q.GetComponent<MeshRenderer>().sharedMaterial;
            const float tileWorld = 2.4f; // bir desen karesinin masadaki boyu
            if (m.HasProperty("_BaseMap"))
            {
                m.SetTexture("_BaseMap", pattern);
                m.SetTextureScale("_BaseMap", new Vector2(tableSize.x / tileWorld, depth / tileWorld));
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.9f, 0.9f, 0.9f));
            return q;
        }

        /// <summary>
        /// Oyuncunun masa yarısının çevresine altın çerçeve (sıra göstergesi). Başta kapalıdır.
        /// </summary>
        public static GameObject BuildZoneOutline(Transform table, GameAssets assets, int playerIndex, Vector2 tableSize)
        {
            var root = new GameObject($"Sıra Çerçevesi {playerIndex + 1}");
            root.transform.SetParent(table, false);
            const float w = 0.12f, inset = 0.1f;
            float x0 = -tableSize.x * 0.5f + inset, x1 = tableSize.x * 0.5f - inset;
            float zIn = SideSign(playerIndex) * (StripHalfDepth + 0.08f);
            float zOut = SideSign(playerIndex) * (tableSize.y * 0.5f - inset);
            float zMid = (zIn + zOut) * 0.5f, depth = Mathf.Abs(zOut - zIn);
            var gold = new Color(1f, 0.82f, 0.25f);
            Quad("Kenar", root.transform, assets, new Vector3(0, 0.008f, zIn), new Vector2(x1 - x0 + w, w), gold);
            Quad("Kenar", root.transform, assets, new Vector3(0, 0.008f, zOut), new Vector2(x1 - x0 + w, w), gold);
            Quad("Kenar", root.transform, assets, new Vector3(x0, 0.008f, zMid), new Vector2(w, depth), gold);
            Quad("Kenar", root.transform, assets, new Vector3(x1, 0.008f, zMid), new Vector2(w, depth), gold);
            foreach (Transform c in root.transform) c.gameObject.layer = 2;
            root.SetActive(false);
            return root;
        }

        /// <summary>
        /// Orta şeritte, zar tepsisinin yanında oyuncuya sorulan sorunun yazısı:
        /// 1. oyuncu için tepsinin sol altında, 2. oyuncu için sağ üstünde (kendi tarafında).
        /// </summary>
        public static Text BuildPromptLabel(Transform table, int playerIndex, Camera cam)
        {
            var root = new GameObject($"Soru Yazısı {playerIndex + 1}").transform;
            root.SetParent(table, false);
            float trayLeft = TrayCenter.x - TraySize.x * 0.5f, trayRight = TrayCenter.x + TraySize.x * 0.5f;
            float x = playerIndex == 0 ? (-9.3f + trayLeft) * 0.5f : trayRight + 2.9f;
            root.localPosition = new Vector3(x, 0f, SideSign(playerIndex) * StripHalfDepth * 0.62f);
            var canvas = WorldCanvas("Soru Canvas", root, new Vector2(1100, 150), 5.6f, 0.01f, cam);
            var t = Ui.Text("Soru", canvas.transform, "", 52, Ui.Gold, TextAnchor.MiddleCenter);
            t.rectTransform.Stretch();
            t.font = MenuStyle.Font;
            t.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.85f);
            return t;
        }

        private static GameObject Quad(string name, Transform parent, GameAssets assets, Vector3 pos, Vector2 size, Color color)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            Object.Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(parent, false);
            q.transform.localPosition = pos;
            q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            q.transform.localScale = new Vector3(size.x, size.y, 1f);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = Tinted(assets.feltMaterial, color);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return q;
        }

        /// <summary>
        /// Projede zaten kullanılan bir malzemenin dokusuz, tek renkli kopyası
        /// (Shader.Find build'de shader'ı bulamayabilir; var olan malzemeyi kopyalamak güvenli).
        /// </summary>
        public static Material Tinted(Material source, Color c)
        {
            var m = new Material(source);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            return m;
        }
    }
}
